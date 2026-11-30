using Moq;
using Sprechen.Speech.State;
using AppSpeechTranscript = Sprechen.Speech.App.Contracts.Services.SpeechTranscript;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.WakeWordEffectScenario;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(ListenForWakeWordEffectTests))]
public sealed class ListenForWakeWordEffectRecoveryTests
{
    [Fact]
    public async Task ExecuteAsync_WhenSpeechToTextThrowsRepeatedly_DispatchesRecognitionFailedEvent()
    {
        // Nach ausgeschöpften Wiederholungen im SpeechRecognitionWorker meldet der Ablauf
        // SpeechAssistantWakeWordRecognitionFailedEvent und endet, damit die Steuerung neu beginnen kann.
        var utterance1 = new CapturedSpeechAudio(SpeechAudioMimeType.Pcm, new[] { new byte[] { 1 } });

        var speechClient = new Mock<ISpeechInputClient>(MockBehavior.Strict);
        speechClient.As<IModeAwareSpeechCaptureClient>()
            .SetupSequence(client => client.RecordAsync(SpeechCaptureMode.ActivationListening, It.IsAny<CancellationToken>()))
            .ReturnsAsync(utterance1)
            .ReturnsAsync(utterance1)
            .ReturnsAsync(utterance1);

        speechClient
            .Setup(client => client.SpeechToTextAsync(It.IsAny<CapturedSpeechAudio>(), "de", It.IsAny<Sprechen.Speech.App.Contracts.Services.RecognitionProfile>(), It.IsAny<CancellationToken>(), It.IsAny<Sprechen.Speech.App.Contracts.Services.SpeechKeyterms?>()))
            .ThrowsAsync(new InvalidOperationException("boom"));

        var context = new WakeWordEffectScenario(speechClient.Object).CreateContext();

        SpeechAssistantEvent? dispatchedEvent = null;
        DispatchMode? dispatchedMode = null;

        var dispatcher = RecordDispatch((@event, mode) =>
        {
            dispatchedEvent = @event;
            dispatchedMode = mode;
        });

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));

        var effect = new ListenForWakeWordEffect("de");
        await effect.ExecuteAsync(context, dispatcher.Object, cts.Token);

        var failedEvent = Assert.IsType<SpeechAssistantWakeWordRecognitionFailedEvent>(dispatchedEvent);
        Assert.Equal(SpeechRecognitionBackoffExhaustedException.CodeValue, failedEvent.Code);
        Assert.True(failedEvent.Recoverable);
        Assert.Equal(DispatchMode.Interrupt, dispatchedMode);
    }

    [Fact]
    public async Task ExecuteAsync_WhenCaptureThrows_ContinuesUntilWakeWordDetected()
    {
        var utterance = new CapturedSpeechAudio(SpeechAudioMimeType.Pcm, new[] { new byte[] { 1 } });

        var speechClient = new Mock<ISpeechInputClient>(MockBehavior.Strict);
        speechClient.As<IModeAwareSpeechCaptureClient>()
            .SetupSequence(client => client.RecordAsync(SpeechCaptureMode.ActivationListening, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("boom"))
            .ReturnsAsync(utterance);

        speechClient
            .Setup(client => client.SpeechToTextAsync(utterance, "de", It.IsAny<Sprechen.Speech.App.Contracts.Services.RecognitionProfile>(), It.IsAny<CancellationToken>(), It.IsAny<Sprechen.Speech.App.Contracts.Services.SpeechKeyterms?>()))
            .ReturnsAsync(new AppSpeechTranscript("Okay", null));

        var context = new WakeWordEffectScenario(speechClient.Object).CreateContext();

        SpeechAssistantEvent? dispatchedEvent = null;
        var dispatcher = RecordDispatch((@event, _) => dispatchedEvent = @event);

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(2));

        var effect = new ListenForWakeWordEffect("de");
        await effect.ExecuteAsync(context, dispatcher.Object, cts.Token);

        var wakeEvent = Assert.IsType<SpeechAssistantWakeWordDetectedEvent>(dispatchedEvent);
        Assert.Equal("Okay", wakeEvent.Transcript);
        Assert.False(wakeEvent.HasCommandText);
    }

    [Fact]
    public async Task ExecuteAsync_WhenRecordingStatePublishThrows_StillDispatchesWakeWordDetected()
    {
        var speechClient = await QueueWakeWordAsync();

        var messageBus = new Mock<IClientMessageBus>(MockBehavior.Strict);
        messageBus
            .Setup(bus => bus.PublishAsync(It.IsAny<SpeechAssistantRecordingStateChanged>()))
            .Returns<SpeechAssistantRecordingStateChanged>(message =>
                message.IsRecording ? ValueTask.CompletedTask : ValueTask.FromException(new InvalidOperationException("boom")));

        var context = new WakeWordEffectScenario(speechClient).CreateContext(messageBus: messageBus.Object);

        SpeechAssistantEvent? dispatchedEvent = null;
        var dispatcher = RecordDispatch((@event, _) => dispatchedEvent = @event);

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(2));

        var effect = new ListenForWakeWordEffect("de");
        await effect.ExecuteAsync(context, dispatcher.Object, cts.Token);

        var wakeEvent = Assert.IsType<SpeechAssistantWakeWordDetectedEvent>(dispatchedEvent);
        Assert.Equal("Okay", wakeEvent.Transcript);
        Assert.False(wakeEvent.HasCommandText);
    }
}
