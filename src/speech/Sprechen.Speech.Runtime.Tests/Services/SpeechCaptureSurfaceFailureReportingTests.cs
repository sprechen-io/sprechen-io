using Sprechen.Proto;
using Microsoft.Extensions.Logging;
using Moq;
using Sprechen.Speech.Runtime.Tests.TestDoubles;

namespace Sprechen.Speech.Runtime.Tests.Services;

public sealed class SpeechCaptureSurfaceFailureReportingTests
{
    [Fact]
    public async Task HandlePressAsync_WhenAssistantStartFails_PublishesFailureAndActivationFailed()
    {
        var assistant = new Mock<ISpeechAssistantService>(MockBehavior.Strict);
        var messageBus = new ClientMessageBus(new RecordingLogger<ClientMessageBus>());
        var feedback = new ClientMessageBusSpeechInteractionSignals(messageBus);
        var logger = new RecordingLogger<SpeechCaptureSurfaceController>();
        var activationStates = new List<SpeechAssistantActivationState>();
        SpeechCaptureFailed? publishedFailure = null;

        using var activationSubscription = messageBus.Subscribe<SpeechAssistantActivationStateChanged>(message =>
        {
            activationStates.Add(message.State);
            return ValueTask.CompletedTask;
        });
        using var failureSubscription = messageBus.Subscribe<SpeechCaptureFailed>(message =>
        {
            publishedFailure = message;
            return ValueTask.CompletedTask;
        });

        assistant
            .Setup(service => service.StartAsync(CancellationToken.None))
            .Returns(() => new ValueTask<SpeechAssistantStartOutcome>(Task.FromException<SpeechAssistantStartOutcome>(new InvalidOperationException("boom"))));

        var microphoneRecorder = new ControlledMicrophoneRecorder();
        using var controller = new SpeechCaptureSurfaceController(assistant.Object, feedback, microphoneRecorder, new RecordingEarconPlayer(), new RecordingPcmAudioPlayer(), logger);

        await controller.HandlePressAsync(CancellationToken.None);

        assistant.Verify(service => service.StartAsync(CancellationToken.None), Times.Once);
        assistant.Verify(service => service.ToggleVoiceInputAsync(CancellationToken.None), Times.Never);
        Assert.Equal(1, microphoneRecorder.ReleaseCallCount);
        Assert.Equal(
            [SpeechAssistantActivationState.Starting, SpeechAssistantActivationState.Failed],
            activationStates);
        Assert.NotNull(publishedFailure);
        Assert.Equal(SpeechErrorCode.Unspecified, publishedFailure.ErrorCode);
        Assert.Contains("boom", publishedFailure.Message, StringComparison.Ordinal);
        Assert.Contains(nameof(InvalidOperationException), publishedFailure.Message, StringComparison.Ordinal);
        Assert.Contains(
            logger.Entries,
            entry => entry.Level == LogLevel.Error &&
                     entry.Message.Contains("Failed to initialize the speech assistant after a speech surface press.", StringComparison.Ordinal));
    }

    [Fact]
    public async Task HandlePressAsync_WhenAssistantStartFails_ReleasesMicrophoneBeforeAnnouncingFailed()
    {
        var assistant = new Mock<ISpeechAssistantService>(MockBehavior.Strict);
        var messageBus = new ClientMessageBus(new RecordingLogger<ClientMessageBus>());
        var feedback = new ClientMessageBusSpeechInteractionSignals(messageBus);
        var logger = new RecordingLogger<SpeechCaptureSurfaceController>();
        var safetyOrdering = new List<string>();

        using var activationSubscription = messageBus.Subscribe<SpeechAssistantActivationStateChanged>(message =>
        {
            if (message.State == SpeechAssistantActivationState.Failed)
            {
                safetyOrdering.Add("announced-failed");
            }

            return ValueTask.CompletedTask;
        });

        assistant
            .Setup(service => service.StartAsync(CancellationToken.None))
            .Returns(() => new ValueTask<SpeechAssistantStartOutcome>(Task.FromException<SpeechAssistantStartOutcome>(new InvalidOperationException("boom"))));

        var microphoneRecorder = new ControlledMicrophoneRecorder(onReleaseInvoked: () => safetyOrdering.Add("released"));
        using var controller = new SpeechCaptureSurfaceController(assistant.Object, feedback, microphoneRecorder, new RecordingEarconPlayer(), new RecordingPcmAudioPlayer(), logger);

        await controller.HandlePressAsync(CancellationToken.None);

        Assert.Equal(["released", "announced-failed"], safetyOrdering);
    }

    [Fact]
    public async Task HandlePressAsync_WhenStartFailsWithPermissionDenied_ReportsMicrophonePermissionDeniedCode()
    {
        var assistant = new Mock<ISpeechAssistantService>(MockBehavior.Strict);
        var messageBus = new ClientMessageBus(new RecordingLogger<ClientMessageBus>());
        var feedback = new ClientMessageBusSpeechInteractionSignals(messageBus);
        var logger = new RecordingLogger<SpeechCaptureSurfaceController>();
        SpeechCaptureFailed? publishedFailure = null;

        using var failureSubscription = messageBus.Subscribe<SpeechCaptureFailed>(message =>
        {
            publishedFailure = message;
            return ValueTask.CompletedTask;
        });

        assistant
            .Setup(service => service.StartAsync(CancellationToken.None))
            .Returns(() => new ValueTask<SpeechAssistantStartOutcome>(Task.FromException<SpeechAssistantStartOutcome>(
                new MicrophoneAcquisitionException(MicrophoneAcquisitionFailureCode.PermissionDenied))));

        using var controller = new SpeechCaptureSurfaceController(assistant.Object, feedback, new ControlledMicrophoneRecorder(), new RecordingEarconPlayer(), new RecordingPcmAudioPlayer(), logger);

        await controller.HandlePressAsync(CancellationToken.None);

        Assert.NotNull(publishedFailure);
        Assert.Equal(SpeechErrorCode.MicrophonePermissionDenied, publishedFailure.ErrorCode);
    }

    [Fact]
    public async Task HandlePressAsync_WhenStartFailsWithDeviceMissing_ReportsMicrophoneUnavailableCode()
    {
        var assistant = new Mock<ISpeechAssistantService>(MockBehavior.Strict);
        var messageBus = new ClientMessageBus(new RecordingLogger<ClientMessageBus>());
        var feedback = new ClientMessageBusSpeechInteractionSignals(messageBus);
        var logger = new RecordingLogger<SpeechCaptureSurfaceController>();
        SpeechCaptureFailed? publishedFailure = null;

        using var failureSubscription = messageBus.Subscribe<SpeechCaptureFailed>(message =>
        {
            publishedFailure = message;
            return ValueTask.CompletedTask;
        });

        assistant
            .Setup(service => service.StartAsync(CancellationToken.None))
            .Returns(() => new ValueTask<SpeechAssistantStartOutcome>(Task.FromException<SpeechAssistantStartOutcome>(
                new MicrophoneAcquisitionException(MicrophoneAcquisitionFailureCode.DeviceNotFound))));

        using var controller = new SpeechCaptureSurfaceController(assistant.Object, feedback, new ControlledMicrophoneRecorder(), new RecordingEarconPlayer(), new RecordingPcmAudioPlayer(), logger);

        await controller.HandlePressAsync(CancellationToken.None);

        Assert.NotNull(publishedFailure);
        Assert.Equal(SpeechErrorCode.MicrophoneUnavailable, publishedFailure.ErrorCode);
    }

    [Theory]
    [InlineData("NotAllowedError: Permission denied")]
    [InlineData("NotFoundError: Requested device not found")]
    public async Task HandlePressAsync_WhenUntypedDiagnosticMentionsMicrophoneFailure_DoesNotGuessCode(string message)
    {
        var assistant = new Mock<ISpeechAssistantService>(MockBehavior.Strict);
        var messageBus = new ClientMessageBus(new RecordingLogger<ClientMessageBus>());
        var feedback = new ClientMessageBusSpeechInteractionSignals(messageBus);
        SpeechCaptureFailed? publishedFailure = null;

        using var failureSubscription = messageBus.Subscribe<SpeechCaptureFailed>(failure =>
        {
            publishedFailure = failure;
            return ValueTask.CompletedTask;
        });

        assistant
            .Setup(service => service.StartAsync(CancellationToken.None))
            .Returns(() => new ValueTask<SpeechAssistantStartOutcome>(Task.FromException<SpeechAssistantStartOutcome>(
                new InvalidOperationException(message))));

        using var controller = new SpeechCaptureSurfaceController(
            assistant.Object,
            feedback,
            new ControlledMicrophoneRecorder(),
            new RecordingEarconPlayer(),
            new RecordingPcmAudioPlayer(),
            new RecordingLogger<SpeechCaptureSurfaceController>());

        await controller.HandlePressAsync(CancellationToken.None);

        Assert.NotNull(publishedFailure);
        Assert.Equal(SpeechErrorCode.Unspecified, publishedFailure.ErrorCode);
    }
}
