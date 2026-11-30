using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Sprechen.Speech.State;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal sealed class WakeWordEffectScenario(
    ISpeechInputClient speechClient,
    IWakeWordProvider? wakeWordProvider = null)
{
    internal SpeechAssistantContext CreateContext(
        IClientMessageBus? messageBus = null,
        ISpeechAssistantTrace? speechAssistantTrace = null,
        IEarconPlayer? earconPlayer = null,
        SpeechSampleRing? sampleRing = null,
        AcousticWakeWordEffectDetector? acousticDetector = null)
    {
        return SpeechAssistantContextTestFactory.Create(
            messageBus is null
                ? new NoOpClientMessageBus().Signals
                : SpeechInteractionSignalsTestFactory.Create(messageBus),
            new UserLanguageState(),
            Mock.Of<IUserLanguageSettingsWorkflow>(),
            speechClient,
            ModeAwareSpeechCapture.Required(speechClient),
            speechClient,
            acousticDetector?.Scorer.Object ?? new UnavailableAcousticWakeWordScorer(),
            new ThresholdAcousticWakeWordTriggerPolicy(),
            new NoOpTextToSpeechPlayer(),
            earconPlayer ?? new NoOpEarconPlayer(),
            wakeWordProvider ?? new FixedWakeWordProvider(["Okay"]),
            acousticDetector?.ConfigurationResolver.Object ?? new AcousticWakeWordDetectorConfigurationResolver(new FirstProfileSelector()),
            new NoOpFormsCatalogDialog(),
            new NoOpFormSelectionDialog(),
            new NoOpVoiceCommandDialog(),
            NullLogger<SpeechAssistantService>.Instance,
            speechAssistantTrace: speechAssistantTrace,
            sampleRing: sampleRing);
    }

    internal static Mock<IEventDispatcher<SpeechAssistantEvent>> RecordDispatch(
        Action<SpeechAssistantEvent, DispatchMode> onDispatch)
    {
        var dispatcher = new Mock<IEventDispatcher<SpeechAssistantEvent>>(MockBehavior.Strict);
        dispatcher
            .Setup(d => d.DispatchAsync(It.IsAny<SpeechAssistantEvent>(), It.IsAny<DispatchMode>(), It.IsAny<CancellationToken>()))
            .Callback<SpeechAssistantEvent, DispatchMode, CancellationToken>((@event, mode, _) => onDispatch(@event, mode))
            .Returns(ValueTask.CompletedTask);
        return dispatcher;
    }

    internal static async Task<QueuedSpeechInputClient> QueueWakeWordAsync()
    {
        var speechClient = new QueuedSpeechInputClient();
        await speechClient.EnqueueRecordingAsync(
            new CapturedSpeechAudio(SpeechAudioMimeType.Pcm, new[] { new byte[] { 1, 2 } }));
        speechClient.EnqueueTranscript("Okay");
        return speechClient;
    }
}
