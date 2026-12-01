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
            SpeechAssistantContextTestFactory.CreateSetup(
                new UserLanguageState(),
                Mock.Of<IUserLanguageSettingsWorkflow>()),
            new(
                speechClient,
                ModeAwareSpeechCapture.Required(speechClient),
                speechClient,
                SampleRing: sampleRing),
            new(
                new NoOpTextToSpeechPlayer(),
                earconPlayer ?? new NoOpEarconPlayer()),
            new(
                wakeWordProvider ?? new FixedWakeWordProvider(["Okay"]),
                acousticDetector?.ConfigurationResolver.Object ?? new AcousticWakeWordDetectorConfigurationResolver(new FirstProfileSelector()),
                acousticDetector?.Scorer.Object ?? new UnavailableAcousticWakeWordScorer(),
                new ThresholdAcousticWakeWordTriggerPolicy()),
            SpeechAssistantContextTestFactory.CreateDialogs(
                new NoOpFormsCatalogDialog(),
                new NoOpFormSelectionDialog(),
                new NoOpVoiceCommandDialog()),
            new(
                NullLogger<SpeechAssistantService>.Instance,
                speechAssistantTrace));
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
        await speechClient.Queue.EnqueueRecordingAsync(
            new CapturedSpeechAudio(SpeechAudioMimeType.Pcm, new[] { new byte[] { 1, 2 } }));
        speechClient.Queue.EnqueueTranscript("Okay");
        return speechClient;
    }
}

internal sealed class RecordedWakeDispatch
{
    private readonly Mock<IEventDispatcher<SpeechAssistantEvent>> _dispatcher;

    internal RecordedWakeDispatch()
    {
        _dispatcher = WakeWordEffectScenario.RecordDispatch((@event, mode) =>
        {
            Event = @event;
            Mode = mode;
        });
    }

    internal static Mock<IEventDispatcher<SpeechAssistantEvent>> RecordEvents(List<SpeechAssistantEvent> events)
        => WakeWordEffectScenario.RecordDispatch((@event, _) =>
        {
            lock (events)
            {
                events.Add(@event);
            }
        });

    internal SpeechAssistantEvent? Event { get; private set; }
    internal DispatchMode? Mode { get; private set; }

    internal ValueTask ExecuteAsync(SpeechAssistantContext context, CancellationToken cancellationToken)
        => new ListenForWakeWordEffect("de").ExecuteAsync(context, _dispatcher.Object, cancellationToken);
}
