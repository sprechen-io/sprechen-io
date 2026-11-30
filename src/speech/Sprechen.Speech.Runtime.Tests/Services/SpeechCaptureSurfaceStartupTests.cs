using Sprechen.Proto;
using Microsoft.Extensions.Logging;
using Moq;
using Sprechen.Speech.Runtime.Tests.TestDoubles;

namespace Sprechen.Speech.Runtime.Tests.Services;

public sealed class SpeechCaptureSurfaceStartupTests
{
    [Fact]
    public async Task HandlePressAsync_WhenAssistantNotStarted_StartsAssistantAndPublishesReadyWithoutToggling()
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

        using var controller = new SpeechCaptureSurfaceController(assistant.Object, feedback, new ControlledMicrophoneRecorder(), new RecordingEarconPlayer(), new RecordingPcmAudioPlayer(), logger);

        await controller.HandlePressAsync(CancellationToken.None);

        assistant.Verify(service => service.StartAsync(CancellationToken.None), Times.Once);
        assistant.Verify(service => service.ToggleVoiceInputAsync(CancellationToken.None), Times.Never);
        Assert.Equal(
            [SpeechAssistantActivationState.Starting, SpeechAssistantActivationState.Ready],
            activationStates);
    }

    // Nach abgebrochenem Einstieg muss der nächste Tastendruck erneut starten, statt eine Sitzung umzuschalten.
    [Fact]
    public async Task HandlePressAsync_WhenTheEntryWasCancelled_StaysNotStartedAndTheNextPressStartsAgain()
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
            .SetupSequence(service => service.StartAsync(CancellationToken.None))
            .Returns(ValueTask.FromResult(SpeechAssistantStartOutcome.CancelledAtEntry))
            .Returns(ValueTask.FromResult(SpeechAssistantStartOutcome.SessionStarted));

        using var controller = new SpeechCaptureSurfaceController(assistant.Object, feedback, new ControlledMicrophoneRecorder(), new RecordingEarconPlayer(), new RecordingPcmAudioPlayer(), logger);

        await controller.HandlePressAsync(CancellationToken.None);
        await controller.HandlePressAsync(CancellationToken.None);

        assistant.Verify(service => service.StartAsync(CancellationToken.None), Times.Exactly(2));
        assistant.Verify(service => service.ToggleVoiceInputAsync(CancellationToken.None), Times.Never);
        Assert.Equal(
            [
                SpeechAssistantActivationState.Starting,
                SpeechAssistantActivationState.NotStarted,
                SpeechAssistantActivationState.Starting,
                SpeechAssistantActivationState.Ready,
            ],
            activationStates);
    }

    [Fact]
    public async Task HandlePressAsync_WhenOnboardingPlaybackFails_PublishesFailedAndRetriesInsteadOfReady()
    {
        var assistant = new Mock<ISpeechAssistantService>(MockBehavior.Strict);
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

        var playbackFailure = new SpeechErrorException(SpeechErrorCode.ProviderFailure, "output graph unavailable");
        assistant
            .SetupSequence(service => service.StartAsync(CancellationToken.None))
            .Returns(new ValueTask<SpeechAssistantStartOutcome>(Task.FromException<SpeechAssistantStartOutcome>(playbackFailure)))
            .Returns(ValueTask.FromResult(SpeechAssistantStartOutcome.SessionStarted));

        using var controller = new SpeechCaptureSurfaceController(
            assistant.Object,
            feedback,
            new ControlledMicrophoneRecorder(),
            new RecordingEarconPlayer(),
            new RecordingPcmAudioPlayer(),
            logger);

        await controller.HandlePressAsync(CancellationToken.None);
        await controller.HandlePressAsync(CancellationToken.None);

        assistant.Verify(service => service.StartAsync(CancellationToken.None), Times.Exactly(2));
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
        Assert.Contains("output graph unavailable", failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task HandlePressAsync_WhenPressHandlingFailsAfterSuccessfulStart_RestartsAssistantOnNextPress()
    {
        var assistant = new Mock<ISpeechAssistantService>(MockBehavior.Strict);
        var messageBus = new ClientMessageBus(new RecordingLogger<ClientMessageBus>());
        var feedback = new ClientMessageBusSpeechInteractionSignals(messageBus);
        var logger = new RecordingLogger<SpeechCaptureSurfaceController>();
        var activationStates = new List<SpeechAssistantActivationState>();
        var failures = new List<SpeechCaptureFailed>();
        var sequence = new MockSequence();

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

        assistant.InSequence(sequence)
            .Setup(service => service.StartAsync(CancellationToken.None))
            .Returns(ValueTask.FromResult(SpeechAssistantStartOutcome.SessionStarted));
        assistant.InSequence(sequence)
            .Setup(service => service.ToggleVoiceInputAsync(CancellationToken.None))
            .Returns(() => new ValueTask<SpeechAssistantActivationState>(Task.FromException<SpeechAssistantActivationState>(new InvalidOperationException("press failed"))));
        assistant.InSequence(sequence)
            .Setup(service => service.StartAsync(CancellationToken.None))
            .Returns(ValueTask.FromResult(SpeechAssistantStartOutcome.SessionStarted));

        using var controller = new SpeechCaptureSurfaceController(assistant.Object, feedback, new ControlledMicrophoneRecorder(), new RecordingEarconPlayer(), new RecordingPcmAudioPlayer(), logger);

        await controller.HandlePressAsync(CancellationToken.None);
        await controller.HandlePressAsync(CancellationToken.None);
        await controller.HandlePressAsync(CancellationToken.None);

        assistant.Verify(service => service.StartAsync(CancellationToken.None), Times.Exactly(2));
        assistant.Verify(service => service.ToggleVoiceInputAsync(CancellationToken.None), Times.Once);
        Assert.Equal(
            [
                SpeechAssistantActivationState.Starting,
                SpeechAssistantActivationState.Ready,
                SpeechAssistantActivationState.Failed,
                SpeechAssistantActivationState.Starting,
                SpeechAssistantActivationState.Ready
            ],
            activationStates);
        Assert.Single(failures);
        Assert.Contains("press failed", failures[0].Message, StringComparison.Ordinal);
    }
}
