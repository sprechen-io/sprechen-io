using Microsoft.Extensions.Logging.Abstractions;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class SpeechAssistantWakeWordTestFixture
{
    public static SpeechAssistantWakeWordDependencies Create(
        SpeechAssistantTestCapture capture,
        WakeWordDetectionDependencies detection,
        ISpeechAssistantTrace trace)
    {
        var runtime = CreateWakeWordRuntime(detection.DetectorConfigurationResolver);
        var modeAwareCaptureClient = capture.ModeAwareCaptureClient
            ?? ModeAwareSpeechCapture.Required(capture.CaptureClient);
        return new SpeechAssistantWakeWordDependencies(
            new SpeechAssistantWakeWordInteractionDependencies(
                modeAwareCaptureClient,
                capture.SegmentSource ?? new CaptureClientSegmentStreamSource(modeAwareCaptureClient),
                capture.SampleRing,
                wakeWordTelemetrySink: new WakeWordTelemetryForwardingSink(
                    trace,
                    NullLogger<WakeWordTelemetryForwardingSink>.Instance)),
            runtime,
            detection.WakeWordProvider,
            detection.DetectorConfigurationResolver,
            detection.AcousticWakeWordScorer,
            detection.AcousticWakeWordTriggerPolicy);
    }

    private static SpeechAssistantWakeWordRuntime CreateWakeWordRuntime(
        IAcousticWakeWordDetectorConfigurationResolver configurationResolver)
    {
        var arbitrator = new WakeWordArbitrator();
        var fallbackStatePublisher = new WakeListeningFallbackStatePublisher();
        var guidanceGate = new WakeRecoveryGuidanceGate(new FixedClock(DateTimeOffset.UnixEpoch));
        var micGate = new MicrophoneAvailabilityGate(new FixedClock(DateTimeOffset.UnixEpoch));
        var captureUnavailableHandler = new WakeCaptureUnavailableHandler(micGate);
        return new SpeechAssistantWakeWordRuntime(
            new WakeWordRuntime(
                new LexicalWakeListenerCoordinator(
                    arbitrator,
                    new WakeAcousticDetectionPath(
                        arbitrator,
                        configurationResolver,
                        fallbackStatePublisher,
                        captureUnavailableHandler),
                    new WakeWordLexicalActivationDispatcher(),
                    new WakeWordMissOutcomeHandler(guidanceGate),
                    guidanceGate,
                    WakeListenerRetryFlow.CreateDefault(micGate, captureUnavailableHandler)),
                fallbackStatePublisher));
    }
}
