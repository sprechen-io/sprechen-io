using Sprechen.Speech.App.Runtime.Services;

namespace Sprechen.VoiceAssistant.WakeRuntime.Dialogs.SpeechAssistant;

/// <summary>
/// Steuert Wiederholungspausen und Mikrofonhinweise. Wiederholungszähler gelten
/// für einen Zuhörlauf, der Zustand der Mikrofonhinweise bleibt laufübergreifend erhalten.
/// </summary>
internal sealed class WakeListenerRetryFlow
{
    private readonly IBackoffPolicy _backoff;
    private readonly IWakeCaptureRetryPacer _pacer;
    private readonly MicrophoneAvailabilityGate _availabilityGate;
    private readonly WakeCaptureUnavailableHandler _unavailableHandler;

    public WakeListenerRetryFlow(
        IBackoffPolicy backoff,
        IWakeCaptureRetryPacer pacer,
        MicrophoneAvailabilityGate availabilityGate,
        WakeCaptureUnavailableHandler unavailableHandler)
    {
        _backoff = backoff ?? throw new ArgumentNullException(nameof(backoff));
        _pacer = pacer ?? throw new ArgumentNullException(nameof(pacer));
        _availabilityGate = availabilityGate ?? throw new ArgumentNullException(nameof(availabilityGate));
        _unavailableHandler = unavailableHandler ?? throw new ArgumentNullException(nameof(unavailableHandler));
    }

    internal static WakeListenerRetryFlow CreateDefault(
        MicrophoneAvailabilityGate availabilityGate,
        WakeCaptureUnavailableHandler unavailableHandler)
        => new(new ExponentialBackoffPolicy(), new TaskWakeCaptureRetryPacer(), availabilityGate, unavailableHandler);

    internal ListeningRun BeginListeningRun(WakeRuntimeContext context)
    {
        _availabilityGate.BeginListeningRun();
        return new ListeningRun(this, context);
    }

    internal void RecordWake() => _availabilityGate.RecordWake();

    internal sealed class ListeningRun(WakeListenerRetryFlow flow, WakeRuntimeContext context)
    {
        private int _consecutiveCaptureFailures;
        private int _consecutiveTranscriptionFailures;

        internal async ValueTask RetryCaptureAsync(
            WakeCaptureUnavailableReason reason,
            CancellationToken cancellationToken)
        {
            var announced = await flow._unavailableHandler
                .HandleAsync(context, reason, cancellationToken)
                .ConfigureAwait(false);

            var retryDelay = flow._backoff.GetDelay(_consecutiveCaptureFailures);
            var guidance = context.MicrophoneAvailabilityGuidance;
            var floorApplies = announced || _consecutiveCaptureFailures + 1 >= guidance.UnavailableThreshold;
            var retryFloor = floorApplies ? guidance.RetryFloor(reason) : TimeSpan.Zero;

            await flow._pacer
                .DelayAsync(retryFloor > retryDelay ? retryFloor : retryDelay, cancellationToken)
                .ConfigureAwait(false);
            _consecutiveCaptureFailures++;
        }

        internal async ValueTask RecordHealthyCaptureAsync(CancellationToken cancellationToken)
        {
            _consecutiveCaptureFailures = 0;
            await flow._unavailableHandler
                .HandleRecoveryAsync(context, cancellationToken)
                .ConfigureAwait(false);
        }

        internal async ValueTask RetryTranscriptionAsync(CancellationToken cancellationToken)
        {
            await flow._pacer
                .DelayAsync(flow._backoff.GetDelay(_consecutiveTranscriptionFailures), cancellationToken)
                .ConfigureAwait(false);
            RecordTranscriptionFailure();
        }

        internal void ResetTranscriptionFailures() => _consecutiveTranscriptionFailures = 0;

        internal void RecordTranscriptionFailure() => _consecutiveTranscriptionFailures++;
    }
}
