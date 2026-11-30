using Moq;

namespace Sprechen.Speech.Runtime.Tests.Services;

public sealed class SpeechCaptureSurfacePressLifecycleTests
{
    [Fact]
    public async Task HandlePressAsync_WhenAssistantAlreadyStarted_HandlesPressWithoutRepublishingActivationState()
    {
        var surface = new SpeechCaptureSurfaceTestSetup();
        var activationStates = new List<SpeechAssistantActivationState>();

        using var activationSubscription = surface.SubscribeToActivationStates(activationStates.Add);

        surface.SetUpStartAndReadyToggle();

        using var controller = surface.CreateController();

        await controller.HandlePressAsync(CancellationToken.None);
        await controller.HandlePressAsync(CancellationToken.None);

        surface.Assistant.Verify(service => service.StartAsync(CancellationToken.None), Times.Once);
        surface.Assistant.Verify(service => service.ToggleVoiceInputAsync(CancellationToken.None), Times.Once);
        Assert.Equal(
            [SpeechAssistantActivationState.Starting, SpeechAssistantActivationState.Ready],
            activationStates);
    }

    [Fact]
    public async Task HandlePressAsync_WhenToggleReturnsPaused_PublishesPausedWithoutReadyOverwrite()
    {
        var surface = new SpeechCaptureSurfaceTestSetup();
        var activationStates = new List<SpeechAssistantActivationState>();
        var sequence = new MockSequence();

        using var activationSubscription = surface.SubscribeToActivationStates(activationStates.Add);

        surface.Assistant.InSequence(sequence)
            .Setup(service => service.StartAsync(CancellationToken.None))
            .Returns(ValueTask.FromResult(SpeechAssistantStartOutcome.SessionStarted));
        surface.Assistant.InSequence(sequence)
            .Setup(service => service.ToggleVoiceInputAsync(CancellationToken.None))
            .Returns(ValueTask.FromResult(SpeechAssistantActivationState.Paused));

        using var controller = surface.CreateController();

        await controller.HandlePressAsync(CancellationToken.None);
        await controller.HandlePressAsync(CancellationToken.None);

        surface.Assistant.Verify(service => service.StartAsync(CancellationToken.None), Times.Once);
        surface.Assistant.Verify(service => service.ToggleVoiceInputAsync(CancellationToken.None), Times.Once);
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
        var surface = new SpeechCaptureSurfaceTestSetup();
        var pressEntered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var allowPressCompletion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        surface.Assistant
            .Setup(service => service.StartAsync(CancellationToken.None))
            .Returns(async () =>
            {
                pressEntered.TrySetResult();
                await allowPressCompletion.Task.ConfigureAwait(false);
                return SpeechAssistantStartOutcome.SessionStarted;
            });

        using var controller = surface.CreateController();

        var handleTask = controller.HandlePressAsync(CancellationToken.None).AsTask();
        await pressEntered.Task;

        controller.Dispose();
        allowPressCompletion.TrySetResult();

        await handleTask;

        surface.Assistant.Verify(service => service.StartAsync(CancellationToken.None), Times.Once);
        surface.Assistant.Verify(service => service.ToggleVoiceInputAsync(CancellationToken.None), Times.Never);
    }
}
