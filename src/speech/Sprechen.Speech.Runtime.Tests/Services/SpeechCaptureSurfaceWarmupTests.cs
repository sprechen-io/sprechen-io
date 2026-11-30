using Sprechen.Proto;
using Microsoft.Extensions.Logging;
using Moq;
using Sprechen.Speech.Runtime.Tests.TestDoubles;

namespace Sprechen.Speech.Runtime.Tests.Services;

public sealed class SpeechCaptureSurfaceWarmupTests
{
    [Fact]
    public async Task HandlePressAsync_OnFirstStart_WarmsEarconEndpointExactlyOnceAcrossPresses()
    {
        // Earconausgabe beim ersten Start vorbereiten und nach erfolgreicher Vorbereitung nicht bei jedem Tastendruck wiederholen.
        var assistant = new Mock<ISpeechAssistantService>(MockBehavior.Strict);
        var messageBus = new ClientMessageBus(new RecordingLogger<ClientMessageBus>());
        var feedback = new ClientMessageBusSpeechInteractionSignals(messageBus);
        var logger = new RecordingLogger<SpeechCaptureSurfaceController>();
        var earconPlayer = new RecordingEarconPlayer();

        assistant
            .Setup(service => service.StartAsync(CancellationToken.None))
            .Returns(ValueTask.FromResult(SpeechAssistantStartOutcome.SessionStarted));
        assistant
            .Setup(service => service.ToggleVoiceInputAsync(CancellationToken.None))
            .Returns(ValueTask.FromResult(SpeechAssistantActivationState.Ready));

        using var controller = new SpeechCaptureSurfaceController(assistant.Object, feedback, new ControlledMicrophoneRecorder(), earconPlayer, new RecordingPcmAudioPlayer(), logger);

        await controller.HandlePressAsync(CancellationToken.None);
        await controller.HandlePressAsync(CancellationToken.None);

        Assert.Equal(1, earconPlayer.WarmupCount);
    }

    [Fact]
    public async Task HandlePressAsync_OnFirstStart_WarmsTtsOutputEndpointExactlyOnceAcrossPresses()
    {
        // Auch die TTS-Ausgabe wird beim ersten Start vorbereitet; erfolgreiches Warmup soll über weitere Tastendrücke erhalten bleiben.
        var assistant = new Mock<ISpeechAssistantService>(MockBehavior.Strict);
        var messageBus = new ClientMessageBus(new RecordingLogger<ClientMessageBus>());
        var feedback = new ClientMessageBusSpeechInteractionSignals(messageBus);
        var logger = new RecordingLogger<SpeechCaptureSurfaceController>();
        var pcmAudioPlayer = new RecordingPcmAudioPlayer();

        assistant
            .Setup(service => service.StartAsync(CancellationToken.None))
            .Returns(ValueTask.FromResult(SpeechAssistantStartOutcome.SessionStarted));
        assistant
            .Setup(service => service.ToggleVoiceInputAsync(CancellationToken.None))
            .Returns(ValueTask.FromResult(SpeechAssistantActivationState.Ready));

        using var controller = new SpeechCaptureSurfaceController(assistant.Object, feedback, new ControlledMicrophoneRecorder(), new RecordingEarconPlayer(), pcmAudioPlayer, logger);

        await controller.HandlePressAsync(CancellationToken.None);
        await controller.HandlePressAsync(CancellationToken.None);

        Assert.Equal(1, pcmAudioPlayer.WarmupCount);
    }

    [Fact]
    public async Task HandlePressAsync_WhenTtsWarmupFails_PublishesFailedAndRetriesBeforeReady()
    {
        // Fehlgeschlagenes Warmup verhindert Ready und muss beim nächsten Startversuch erneut ausgeführt werden.
        var assistant = new Mock<ISpeechAssistantService>(MockBehavior.Strict);
        var pcmAudioPlayer = new Mock<IPcmAudioPlayer>(MockBehavior.Strict);
        var messageBus = new ClientMessageBus(new RecordingLogger<ClientMessageBus>());
        var feedback = new ClientMessageBusSpeechInteractionSignals(messageBus);
        var logger = new RecordingLogger<SpeechCaptureSurfaceController>();
        var activationStates = new List<SpeechAssistantActivationState>();
        var failures = new List<SpeechCaptureFailed>();

        using var activationSubscription = messageBus.Subscribe<SpeechAssistantActivationStateChanged>(message =>
        {
            activationStates.Add(message.State);
            return ValueTask.CompletedTask;
        });
        using var failureSubscription = messageBus.Subscribe<SpeechCaptureFailed>(message =>
        {
            failures.Add(message);
            return ValueTask.CompletedTask;
        });

        var warmupFailure = new SpeechErrorException(
            SpeechErrorCode.ProviderFailure,
            "NotAllowedError while keep-alive floor was unavailable");
        pcmAudioPlayer
            .SetupSequence(player => player.WarmupAsync(CancellationToken.None))
            .Returns(new ValueTask(Task.FromException(warmupFailure)))
            .Returns(ValueTask.CompletedTask);
        assistant
            .Setup(service => service.StartAsync(CancellationToken.None))
            .Returns(ValueTask.FromResult(SpeechAssistantStartOutcome.SessionStarted));

        using var controller = new SpeechCaptureSurfaceController(
            assistant.Object,
            feedback,
            new ControlledMicrophoneRecorder(),
            new RecordingEarconPlayer(),
            pcmAudioPlayer.Object,
            logger);

        await controller.HandlePressAsync(CancellationToken.None);
        await controller.HandlePressAsync(CancellationToken.None);

        pcmAudioPlayer.Verify(player => player.WarmupAsync(CancellationToken.None), Times.Exactly(2));
        assistant.Verify(service => service.StartAsync(CancellationToken.None), Times.Once);
        assistant.Verify(service => service.ToggleVoiceInputAsync(CancellationToken.None), Times.Never);
        Assert.Equal(
            [
                SpeechAssistantActivationState.Starting,
                SpeechAssistantActivationState.Failed,
                SpeechAssistantActivationState.Starting,
                SpeechAssistantActivationState.Ready
            ],
            activationStates);
        var failure = Assert.Single(failures);
        Assert.Equal(
            SpeechErrorCode.Unspecified,
            failure.ErrorCode); // Allgemeiner Startfehler statt eines Fehlers während laufender Erkennung.
        Assert.Contains("NotAllowedError", failure.Message, StringComparison.Ordinal);
    }
}
