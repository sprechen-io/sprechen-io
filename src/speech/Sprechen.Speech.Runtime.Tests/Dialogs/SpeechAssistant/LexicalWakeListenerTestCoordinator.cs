using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.LexicalWakeListenerTestParameters;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class LexicalWakeListenerTestCoordinator
{
    internal static async Task RunLexicalAsync(
        LexicalWakeListenerCoordinator loop,
        SpeechAssistantContext context,
        IWakeRuntimeOutcomeSink outcomeSink,
        LexicalWakeListenerRunParameters parameters)
    {
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        await loop.RunAsync(CreateWakeRuntimeContext(context), outcomeSink, parameters, cts.Token);
    }

    internal static LexicalWakeListenerCoordinator CreateLoop(
        IWakeArbitrator? arbitrator = null,
        IBackoffPolicy? captureFailureBackoff = null,
        IWakeCaptureRetryPacer? captureRetryPacer = null,
        MicrophoneAvailabilityGate? microphoneAvailabilityGate = null)
    {
        var resolvedArbitrator = arbitrator ?? new WakeWordArbitrator();
        var fallbackStatePublisher = new WakeListeningFallbackStatePublisher();
        var guidanceGate = CreateGuidanceGate();
        var micGate = microphoneAvailabilityGate ?? CreateMicGate();
        var captureUnavailableHandler = new WakeCaptureUnavailableHandler(micGate);
        return new LexicalWakeListenerCoordinator(
            resolvedArbitrator,
            new WakeAcousticDetectionPath(
                resolvedArbitrator,
                new AcousticWakeWordDetectorConfigurationResolver(new FirstProfileSelector()),
                fallbackStatePublisher,
                captureUnavailableHandler),
            new WakeWordLexicalActivationDispatcher(),
            new WakeWordMissOutcomeHandler(guidanceGate),
            guidanceGate,
            new WakeListenerRetryFlow(
                captureFailureBackoff ?? new ExponentialBackoffPolicy(),
                captureRetryPacer ?? new ImmediateWakeCaptureRetryPacer(),
                micGate,
                captureUnavailableHandler));
    }

    internal static WakeRecoveryGuidanceGate CreateGuidanceGate()
        => new(new FixedClock(DateTimeOffset.UnixEpoch));

    internal static MicrophoneAvailabilityGate CreateMicGate()
        => new(new FixedClock(DateTimeOffset.UnixEpoch));

    internal static WakeRuntimeContext CreateWakeRuntimeContext(
        SpeechAssistantContext context,
        MicrophoneAvailabilityGuidance? microphoneAvailabilityGuidance = null,
        ITextToSpeechPlayer? textToSpeechPlayer = null,
        IWakeMissDiagnosticsReporter? wakeMissDiagnosticsReporter = null)
    {
        var interaction = context.InteractionDependencies;
        var wakeWord = interaction.WakeWordDependencies;
        var wakeWordInteraction = wakeWord.InteractionDependencies;
        return new WakeRuntimeContext(
            wakeWord.CreateDetectionDependencies(),
            new WakeRuntimeCaptureDependencies(
                interaction.Capture.SpeechRecognitionWorker,
                wakeWordInteraction.SegmentStreamSource),
            new WakeRuntimeFeedbackDependencies(
                interaction.SpeechInteractionSignals,
                playback: new(
                    interaction.Playback.EarconPlayer,
                    textToSpeechPlayer ?? interaction.Playback.TextToSpeechPlayer),
                guidance: new(
                    RecoveryGuidance: null,
                    microphoneAvailabilityGuidance ?? DefaultMicrophoneAvailabilityGuidance()),
                diagnostics: new(wakeWordInteraction.WakeWordTelemetrySink, wakeMissDiagnosticsReporter)));
    }

    private static MicrophoneAvailabilityGuidance DefaultMicrophoneAvailabilityGuidance()
        => new(
            text: new(
                "device unavailable",
                "permission denied",
                "microphone unavailable",
                "microphone recovered",
                LexicalWakeListenerTestParameters.IsoCode),
            escalation: new(UnavailableThreshold: 3, Cooldown: TimeSpan.Zero, MaxCooldown: TimeSpan.Zero));
}
