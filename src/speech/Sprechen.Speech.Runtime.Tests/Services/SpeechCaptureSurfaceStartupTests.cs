using Sprechen.Proto;
using Moq;

namespace Sprechen.Speech.Runtime.Tests.Services;

public sealed class SpeechCaptureSurfaceStartupTests
{
    [Fact]
    public async Task HandlePressAsync_WhenAssistantNotStarted_StartsAssistantAndPublishesReadyWithoutToggling()
    {
        var surface = new SpeechCaptureSurfaceTestSetup();
        using var activationSubscription = surface.RecordActivationStates();

        surface.SetUpSuccessfulStart();

        using var controller = surface.CreateController();

        await controller.HandlePressAsync(CancellationToken.None);

        surface.Assistant.Verify(service => service.StartAsync(CancellationToken.None), Times.Once);
        surface.Assistant.Verify(service => service.ToggleVoiceInputAsync(CancellationToken.None), Times.Never);
        Assert.Equal(
            [SpeechAssistantActivationState.Starting, SpeechAssistantActivationState.Ready],
            surface.ActivationStates);
    }

    // Nach abgebrochenem Einstieg muss der nächste Tastendruck erneut starten, statt eine Sitzung umzuschalten.
    [Fact]
    public async Task HandlePressAsync_WhenTheEntryWasCancelled_StaysNotStartedAndTheNextPressStartsAgain()
    {
        var surface = new SpeechCaptureSurfaceTestSetup();
        using var activationSubscription = surface.RecordActivationStates();

        surface.Assistant
            .SetupSequence(service => service.StartAsync(CancellationToken.None))
            .Returns(ValueTask.FromResult(SpeechAssistantStartOutcome.CancelledAtEntry))
            .Returns(ValueTask.FromResult(SpeechAssistantStartOutcome.SessionStarted));

        using var controller = surface.CreateController();

        await SpeechCaptureSurfaceTestSetup.PressTwiceAsync(controller);

        surface.Assistant.Verify(service => service.StartAsync(CancellationToken.None), Times.Exactly(2));
        surface.Assistant.Verify(service => service.ToggleVoiceInputAsync(CancellationToken.None), Times.Never);
        Assert.Equal(
            [
                SpeechAssistantActivationState.Starting,
                SpeechAssistantActivationState.NotStarted,
                SpeechAssistantActivationState.Starting,
                SpeechAssistantActivationState.Ready,
            ],
            surface.ActivationStates);
    }

    [Fact]
    public async Task HandlePressAsync_WhenOnboardingPlaybackFails_PublishesFailedAndRetriesInsteadOfReady()
    {
        var surface = new SpeechCaptureSurfaceTestSetup();
        using var activationSubscription = surface.RecordActivationStates();
        using var failureSubscription = surface.RecordFailures();

        var playbackFailure = new SpeechErrorException(SpeechErrorCode.ProviderFailure, "output graph unavailable");
        surface.Assistant
            .SetupSequence(service => service.StartAsync(CancellationToken.None))
            .Returns(new ValueTask<SpeechAssistantStartOutcome>(Task.FromException<SpeechAssistantStartOutcome>(playbackFailure)))
            .Returns(ValueTask.FromResult(SpeechAssistantStartOutcome.SessionStarted));

        using var controller = surface.CreateController();

        await SpeechCaptureSurfaceTestSetup.PressTwiceAsync(controller);

        surface.Assistant.Verify(service => service.StartAsync(CancellationToken.None), Times.Exactly(2));
        surface.Assistant.Verify(service => service.ToggleVoiceInputAsync(CancellationToken.None), Times.Never);
        Assert.Equal(
            [
                SpeechAssistantActivationState.Starting,
                SpeechAssistantActivationState.Failed,
                SpeechAssistantActivationState.Starting,
                SpeechAssistantActivationState.Ready
            ],
            surface.ActivationStates);
        var failure = Assert.Single(surface.Failures);
        Assert.Equal(
            SpeechErrorCode.Unspecified,
            failure.ErrorCode); // Allgemeiner Startfehler statt eines Fehlers während laufender Erkennung.
        Assert.Contains("output graph unavailable", failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task HandlePressAsync_WhenPressHandlingFailsAfterSuccessfulStart_RestartsAssistantOnNextPress()
    {
        var surface = new SpeechCaptureSurfaceTestSetup();
        var sequence = new MockSequence();

        using var activationSubscription = surface.RecordActivationStates();
        using var failureSubscription = surface.RecordFailures();

        surface.Assistant.InSequence(sequence)
            .Setup(service => service.StartAsync(CancellationToken.None))
            .Returns(ValueTask.FromResult(SpeechAssistantStartOutcome.SessionStarted));
        surface.Assistant.InSequence(sequence)
            .Setup(service => service.ToggleVoiceInputAsync(CancellationToken.None))
            .Returns(() => new ValueTask<SpeechAssistantActivationState>(Task.FromException<SpeechAssistantActivationState>(new InvalidOperationException("press failed"))));
        surface.Assistant.InSequence(sequence)
            .Setup(service => service.StartAsync(CancellationToken.None))
            .Returns(ValueTask.FromResult(SpeechAssistantStartOutcome.SessionStarted));

        using var controller = surface.CreateController();

        await controller.HandlePressAsync(CancellationToken.None);
        await controller.HandlePressAsync(CancellationToken.None);
        await controller.HandlePressAsync(CancellationToken.None);

        surface.Assistant.Verify(service => service.StartAsync(CancellationToken.None), Times.Exactly(2));
        surface.Assistant.Verify(service => service.ToggleVoiceInputAsync(CancellationToken.None), Times.Once);
        Assert.Equal(
            [
                SpeechAssistantActivationState.Starting,
                SpeechAssistantActivationState.Ready,
                SpeechAssistantActivationState.Failed,
                SpeechAssistantActivationState.Starting,
                SpeechAssistantActivationState.Ready
            ],
            surface.ActivationStates);
        Assert.Single(surface.Failures);
        Assert.Contains("press failed", surface.Failures[0].Message, StringComparison.Ordinal);
    }
}
