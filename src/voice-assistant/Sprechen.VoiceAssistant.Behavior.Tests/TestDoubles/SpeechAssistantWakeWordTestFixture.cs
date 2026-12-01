namespace Sprechen.VoiceAssistant.Behavior.Tests.TestDoubles;

internal static class SpeechAssistantWakeWordTestFixture
{
    public static SpeechAssistantWakeWordDependencies Create(ISpeechInputClient speechInputClient, IWakeWordProvider wakeWordProvider)
    {
        var acousticConfigurationResolver = new TestAcousticWakeWordDetectorConfigurationResolver();
        // Der Adapter führt dem Dialog zur Aktivierungserkennung die vorbereiteten Aufnahmen als fortlaufende Segmente zu.
        var modeAwareCaptureClient = ModeAwareSpeechCapture.Required(speechInputClient);
        return new SpeechAssistantWakeWordDependencies(
            new SpeechAssistantWakeWordInteractionDependencies(
                modeAwareCaptureClient,
                new CaptureClientSegmentStreamSource(modeAwareCaptureClient)),
            CreateWakeWordRuntime(acousticConfigurationResolver),
            wakeWordProvider,
            acousticConfigurationResolver,
            new ThrowingAcousticWakeWordScorer(),
            new NoOpAcousticWakeWordTriggerPolicy());
    }

    private static SpeechAssistantWakeWordRuntime CreateWakeWordRuntime(
        IAcousticWakeWordDetectorConfigurationResolver configurationResolver)
    {
        var arbitrator = new WakeWordArbitrator();
        var fallbackStatePublisher = new WakeListeningFallbackStatePublisher();
        var guidanceGate = new WakeRecoveryGuidanceGate(new FixedSystemClock(DateTimeOffset.UnixEpoch));
        var micGate = new MicrophoneAvailabilityGate(new FixedSystemClock(DateTimeOffset.UnixEpoch));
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
