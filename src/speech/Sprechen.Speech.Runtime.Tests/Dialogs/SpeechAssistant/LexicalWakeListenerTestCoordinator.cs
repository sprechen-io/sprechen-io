using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.LexicalWakeListenerTestParameters;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class LexicalWakeListenerTestCoordinator
{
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
        var wakeWordInteractionDependencies = context.InteractionDependencies.WakeWordInteractionDependencies;
        return new WakeRuntimeContext(
            new WakeWordDetectionDependencies(
                context.SetupDependencies.WakeWordProvider,
                context.SetupDependencies.AcousticWakeWordDetectorConfigurationResolver,
                wakeWordInteractionDependencies.AcousticWakeWordScorer,
                wakeWordInteractionDependencies.AcousticWakeWordTriggerPolicy),
            new WakeRuntimeCaptureDependencies(
                context.InteractionDependencies.SpeechRecognitionWorker,
                wakeWordInteractionDependencies.SegmentStreamSource),
            new WakeRuntimeFeedbackDependencies(
                context.InteractionDependencies.SpeechInteractionSignals,
                wakeWordInteractionDependencies.WakeWordTelemetrySink,
                context.InteractionDependencies.EarconPlayer,
                textToSpeechPlayer ?? context.InteractionDependencies.TextToSpeechPlayer,
                recoveryGuidance: null,
                microphoneAvailabilityGuidance ?? DefaultMicrophoneAvailabilityGuidance(),
                wakeMissDiagnosticsReporter));
    }

    private static MicrophoneAvailabilityGuidance DefaultMicrophoneAvailabilityGuidance()
        => new(
            "device unavailable",
            "permission denied",
            "microphone unavailable",
            "microphone recovered",
            LexicalWakeListenerTestParameters.IsoCode,
            unavailableThreshold: 3,
            cooldown: TimeSpan.Zero,
            maxCooldown: TimeSpan.Zero);
}
