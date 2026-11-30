using Sprechen.Speech.App.Contracts.Services;

namespace Sprechen.VoiceAssistant.WakeRuntime.Dialogs.SpeechAssistant;

/// <summary>
/// Koordiniert Aufnahme, Transkription und Aktivierung anhand des erkannten
/// Texts sowie das anschließende Aufräumen. Zuvor kann die akustische
/// Erkennung den Assistenten bereits aktivieren.
/// </summary>
internal sealed class LexicalWakeListenerCoordinator
{
    private readonly IWakeArbitrator _arbitrator;
    private readonly WakeAcousticDetectionPath _acousticDetectionPath;
    private readonly WakeWordLexicalActivationDispatcher _activationDispatcher;
    private readonly WakeWordMissOutcomeHandler _missOutcomeHandler;
    private readonly WakeRecoveryGuidanceGate _guidanceGate;
    private readonly WakeListenerRetryFlow _retryFlow;

    public LexicalWakeListenerCoordinator(
        IWakeArbitrator arbitrator,
        WakeAcousticDetectionPath acousticDetectionPath,
        WakeWordLexicalActivationDispatcher activationDispatcher,
        WakeWordMissOutcomeHandler missOutcomeHandler,
        WakeRecoveryGuidanceGate guidanceGate,
        WakeListenerRetryFlow retryFlow)
    {
        _arbitrator = arbitrator ?? throw new ArgumentNullException(nameof(arbitrator));
        _acousticDetectionPath = acousticDetectionPath ?? throw new ArgumentNullException(nameof(acousticDetectionPath));
        _activationDispatcher = activationDispatcher ?? throw new ArgumentNullException(nameof(activationDispatcher));
        _missOutcomeHandler = missOutcomeHandler ?? throw new ArgumentNullException(nameof(missOutcomeHandler));
        _guidanceGate = guidanceGate ?? throw new ArgumentNullException(nameof(guidanceGate));
        _retryFlow = retryFlow ?? throw new ArgumentNullException(nameof(retryFlow));
    }

    public async ValueTask RunAsync(
        WakeRuntimeContext context,
        IWakeRuntimeOutcomeSink outcomeSink,
        LexicalWakeListenerRunParameters parameters,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(outcomeSink);
        ArgumentNullException.ThrowIfNull(parameters);

        if (string.IsNullOrWhiteSpace(parameters.SelectedIsoCode))
        {
            throw new ArgumentException(
                "LexicalWakeListenerRunParameters.SelectedIsoCode must be a non-empty string.",
                nameof(parameters));
        }

        if (string.IsNullOrWhiteSpace(parameters.CorrelationId))
        {
            throw new ArgumentException(
                "LexicalWakeListenerRunParameters.CorrelationId must be a non-empty string.",
                nameof(parameters));
        }

        ArgumentNullException.ThrowIfNull(parameters.Inventory);
        ArgumentNullException.ThrowIfNull(parameters.DetectorConfiguration);

        var correlationId = parameters.CorrelationId;
        var selectedIsoCode = parameters.SelectedIsoCode;
        var wakeWordInventory = parameters.Inventory;
        var detectorConfiguration = parameters.DetectorConfiguration;

        var telemetry = context.WakeWordTelemetrySink;
        var wakeUtteranceCapturePhase = new WakeUtteranceCapturePhase(telemetry, correlationId);
        var wakeTranscriptionPhase = new WakeTranscriptionPhase(
            context.SpeechRecognitionWorker,
            outcomeSink,
            telemetry,
            correlationId);
        var wakeLexicalOutcomeResolver = new WakeLexicalOutcomeResolver(_arbitrator, _missOutcomeHandler);
        var wakeListeningTeardown = new WakeListeningTeardown();

        var retryRun = _retryFlow.BeginListeningRun(context);

        try
        {
            var acousticActivated = await _acousticDetectionPath
                .TryActivateOrFallbackAsync(
                    context,
                    outcomeSink,
                    correlationId,
                    wakeWordInventory,
                    detectorConfiguration,
                    cancellationToken)
                .ConfigureAwait(false);
            if (acousticActivated)
            {
                // Auch eine akustische Aktivierung sperrt weitere Erkennungshinweise
                // für die Lebensdauer dieser Instanz, ebenso wie eine Aktivierung anhand von Text.
                _guidanceGate.RecordWake();
                _retryFlow.RecordWake();
                return;
            }

            var segmentStreamSource = context.SegmentStreamSource;
            // Der Start der fortlaufenden Segmentquelle gehört zur Audioerfassung.
            // Ein dabei klassifizierter Mikrofonfehler nimmt denselben Hinweis- und
            // Wiederholungsweg wie ein Ausfall während einer späteren Erfassung.
            var listening = false;

            while (!cancellationToken.IsCancellationRequested)
            {
                var captureOutcome = listening
                    ? await wakeUtteranceCapturePhase.CaptureAsync(
                            segmentStreamSource,
                            cancellationToken)
                        .ConfigureAwait(false)
                    : await wakeUtteranceCapturePhase.BeginListeningAsync(
                            segmentStreamSource,
                            cancellationToken)
                        .ConfigureAwait(false);

                if (captureOutcome.Failed)
                {
                    await retryRun
                        .RetryCaptureAsync(captureOutcome.UnavailableReason, cancellationToken)
                        .ConfigureAwait(false);
                    continue;
                }

                if (!listening)
                {
                    // Die Quelle hat den Start angenommen. Erst ein tatsächlicher Erfassungszyklus
                    // entscheidet, ob ein zuvor angekündigter Ausfall behoben ist.
                    listening = true;
                    continue;
                }

                await retryRun
                    .RecordHealthyCaptureAsync(cancellationToken)
                    .ConfigureAwait(false);

                var utterance = captureOutcome.Audio;
                if (utterance is null)
                {
                    continue;
                }

                // Den Zeitanker vor der Transkription für die spätere Segmentzusammenführung
                // erfassen. Eine gegebenenfalls notwendige Entwarnung ist hier bereits abgearbeitet.
                var capturedAt = DateTimeOffset.UtcNow;

                var transcriptionOutcome = await wakeTranscriptionPhase.TranscribeAsync(
                        utterance,
                        selectedIsoCode,
                        wakeWordInventory,
                        cancellationToken)
                    .ConfigureAwait(false);

                if (transcriptionOutcome.Disposition == WakeTranscriptionDisposition.Rejected)
                {
                    return;
                }

                if (transcriptionOutcome.Disposition == WakeTranscriptionDisposition.Faulted)
                {
                    await retryRun
                        .RetryTranscriptionAsync(cancellationToken)
                        .ConfigureAwait(false);
                    continue;
                }

                retryRun.ResetTranscriptionFailures();

                if (transcriptionOutcome.Disposition == WakeTranscriptionDisposition.NoSpeech)
                {
                    continue;
                }

                if (!transcriptionOutcome.TryGetRecognized(out var transcript))
                {
                    // Ergebnisart ohne verfügbares Transkript: Der Transkriptionsfehlerzähler
                    // steigt, der nächste Zyklus beginnt ohne zusätzliche Wartezeit.
                    retryRun.RecordTranscriptionFailure();
                    continue;
                }

                var (activation, continueListening) = await wakeLexicalOutcomeResolver.ResolveAsync(
                        context,
                        outcomeSink,
                        telemetry,
                        correlationId,
                        wakeWordInventory,
                        new WakeCapturedTranscript(transcript, capturedAt),
                        cancellationToken)
                    .ConfigureAwait(false);
                if (continueListening)
                {
                    continue;
                }

                if (activation is null)
                {
                    throw new InvalidOperationException("Lexical wake outcome did not return an activation or a continuation.");
                }

                // Nach der ersten Aktivierung anhand von Text weitere gesprochene
                // Erkennungshinweise über diese Instanz sperren.
                _guidanceGate.RecordWake();
                _retryFlow.RecordWake();
                await _activationDispatcher
                    .DispatchAsync(context, outcomeSink, telemetry, correlationId, activation, wakeWordInventory)
                    .ConfigureAwait(false);
                return;
            }
        }
        finally
        {
            await wakeListeningTeardown
                .StopAsync(context.SegmentStreamSource)
                .ConfigureAwait(false);
            wakeLexicalOutcomeResolver.Reset();
        }
    }
}
