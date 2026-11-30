using Microsoft.Extensions.Logging;
using Moq;
using Sprechen.Speech.Runtime.Tests.TestDoubles;

namespace Sprechen.Speech.Runtime.Tests.Services;

public sealed class SpeechCaptureSurfacePressLifecycleTests
{
    [Fact]
    public async Task HandlePressAsync_WhenAssistantAlreadyStarted_HandlesPressWithoutRepublishingActivationState()
    {
        var assistant = new Mock<ISpeechAssistantService>(MockBehavior.Strict);
        var messageBus = new ClientMessageBus(new RecordingLogger<ClientMessageBus>());
        var feedback = new ClientMessageBusSpeechInteractionSignals(messageBus);
        var logger = new RecordingLogger<SpeechCaptureSurfaceController>();
        var activationStates = new List<SpeechAssistantActivationState>();

        using var activationSubscription = messageBus.Subscribe<SpeechAssistantActivationStateChanged>(message =>
        {
            activationStates.Add(message.State);
            return ValueTask.CompletedTask;
        });

        assistant
            .Setup(service => service.StartAsync(CancellationToken.None))
            .Returns(ValueTask.FromResult(SpeechAssistantStartOutcome.SessionStarted));
        assistant
            .Setup(service => service.ToggleVoiceInputAsync(CancellationToken.None))
            .Returns(ValueTask.FromResult(SpeechAssistantActivationState.Ready));

        using var controller = new SpeechCaptureSurfaceController(assistant.Object, feedback, new ControlledMicrophoneRecorder(), new RecordingEarconPlayer(), new RecordingPcmAudioPlayer(), logger);

        await controller.HandlePressAsync(CancellationToken.None);
        await controller.HandlePressAsync(CancellationToken.None);

        assistant.Verify(service => service.StartAsync(CancellationToken.None), Times.Once);
        assistant.Verify(service => service.ToggleVoiceInputAsync(CancellationToken.None), Times.Once);
        Assert.Equal(
            [SpeechAssistantActivationState.Starting, SpeechAssistantActivationState.Ready],
            activationStates);
    }

    [Fact]
    public async Task HandlePressAsync_WhenToggleReturnsPaused_PublishesPausedWithoutReadyOverwrite()
    {
        var assistant = new Mock<ISpeechAssistantService>(MockBehavior.Strict);
        var messageBus = new ClientMessageBus(new RecordingLogger<ClientMessageBus>());
        var feedback = new ClientMessageBusSpeechInteractionSignals(messageBus);
        var logger = new RecordingLogger<SpeechCaptureSurfaceController>();
        var activationStates = new List<SpeechAssistantActivationState>();
        var sequence = new MockSequence();

        using var activationSubscription = messageBus.Subscribe<SpeechAssistantActivationStateChanged>(message =>
        {
            activationStates.Add(message.State);
            return ValueTask.CompletedTask;
        });

        assistant.InSequence(sequence)
            .Setup(service => service.StartAsync(CancellationToken.None))
            .Returns(ValueTask.FromResult(SpeechAssistantStartOutcome.SessionStarted));
        assistant.InSequence(sequence)
            .Setup(service => service.ToggleVoiceInputAsync(CancellationToken.None))
            .Returns(ValueTask.FromResult(SpeechAssistantActivationState.Paused));

        using var controller = new SpeechCaptureSurfaceController(assistant.Object, feedback, new ControlledMicrophoneRecorder(), new RecordingEarconPlayer(), new RecordingPcmAudioPlayer(), logger);

        await controller.HandlePressAsync(CancellationToken.None);
        await controller.HandlePressAsync(CancellationToken.None);

        assistant.Verify(service => service.StartAsync(CancellationToken.None), Times.Once);
        assistant.Verify(service => service.ToggleVoiceInputAsync(CancellationToken.None), Times.Once);
        Assert.Equal(
            [
                SpeechAssistantActivationState.Starting,
                SpeechAssistantActivationState.Ready,
                SpeechAssistantActivationState.Paused
            ],
            activationStates);
    }

    [Fact]
    public async Task HandlePressAsync_WhenControllerDisposedDuringPress_DoesNotThrowFromSemaphoreRelease()
    {
        var assistant = new Mock<ISpeechAssistantService>(MockBehavior.Strict);
        var messageBus = new ClientMessageBus(new RecordingLogger<ClientMessageBus>());
        var feedback = new ClientMessageBusSpeechInteractionSignals(messageBus);
        var logger = new RecordingLogger<SpeechCaptureSurfaceController>();
        var pressEntered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var allowPressCompletion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        assistant
            .Setup(service => service.StartAsync(CancellationToken.None))
            .Returns(async () =>
            {
                pressEntered.TrySetResult();
                await allowPressCompletion.Task.ConfigureAwait(false);
                return SpeechAssistantStartOutcome.SessionStarted;
            });

        using var controller = new SpeechCaptureSurfaceController(assistant.Object, feedback, new ControlledMicrophoneRecorder(), new RecordingEarconPlayer(), new RecordingPcmAudioPlayer(), logger);

        var handleTask = controller.HandlePressAsync(CancellationToken.None).AsTask();
        await pressEntered.Task;

        controller.Dispose();
        allowPressCompletion.TrySetResult();

        await handleTask;

        assistant.Verify(service => service.StartAsync(CancellationToken.None), Times.Once);
        assistant.Verify(service => service.ToggleVoiceInputAsync(CancellationToken.None), Times.Never);
    }
}
