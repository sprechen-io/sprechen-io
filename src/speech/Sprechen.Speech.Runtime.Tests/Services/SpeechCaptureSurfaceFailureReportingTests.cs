using Sprechen.Proto;
using Microsoft.Extensions.Logging;
using Moq;

namespace Sprechen.Speech.Runtime.Tests.Services;

public sealed class SpeechCaptureSurfaceFailureReportingTests
{
    [Fact]
    public async Task HandlePressAsync_WhenAssistantStartFails_PublishesFailureAndActivationFailed()
    {
        var surface = new SpeechCaptureSurfaceTestSetup();
        var activationStates = new List<SpeechAssistantActivationState>();
        SpeechCaptureFailed? publishedFailure = null;

        using var activationSubscription = surface.SubscribeToActivationStates(activationStates.Add);
        using var failureSubscription = surface.SubscribeToFailures(failure => publishedFailure = failure);

        surface.SetUpStartFailure(() => new InvalidOperationException("boom"));

        var microphoneRecorder = new ControlledMicrophoneRecorder();
        using var controller = surface.CreateController(microphoneRecorder: microphoneRecorder);

        await controller.HandlePressAsync(CancellationToken.None);

        surface.Assistant.Verify(service => service.StartAsync(CancellationToken.None), Times.Once);
        surface.Assistant.Verify(service => service.ToggleVoiceInputAsync(CancellationToken.None), Times.Never);
        Assert.Equal(1, microphoneRecorder.ReleaseCallCount);
        Assert.Equal(
            [SpeechAssistantActivationState.Starting, SpeechAssistantActivationState.Failed],
            activationStates);
        Assert.NotNull(publishedFailure);
        Assert.Equal(SpeechErrorCode.Unspecified, publishedFailure.ErrorCode);
        Assert.Contains("boom", publishedFailure.Message, StringComparison.Ordinal);
        Assert.Contains(nameof(InvalidOperationException), publishedFailure.Message, StringComparison.Ordinal);
        Assert.Contains(
            surface.Logger.Entries,
            entry => entry.Level == LogLevel.Error &&
                     entry.Message.Contains("Failed to initialize the speech assistant after a speech surface press.", StringComparison.Ordinal));
    }

    [Fact]
    public async Task HandlePressAsync_WhenAssistantStartFails_ReleasesMicrophoneBeforeAnnouncingFailed()
    {
        var surface = new SpeechCaptureSurfaceTestSetup();
        var safetyOrdering = new List<string>();

        using var activationSubscription = surface.SubscribeToActivationStates(state =>
        {
            if (state == SpeechAssistantActivationState.Failed)
            {
                safetyOrdering.Add("announced-failed");
            }
        });

        surface.SetUpStartFailure(() => new InvalidOperationException("boom"));

        var microphoneRecorder = new ControlledMicrophoneRecorder(onReleaseInvoked: () => safetyOrdering.Add("released"));
        using var controller = surface.CreateController(microphoneRecorder: microphoneRecorder);

        await controller.HandlePressAsync(CancellationToken.None);

        Assert.Equal(["released", "announced-failed"], safetyOrdering);
    }

    [Fact]
    public async Task HandlePressAsync_WhenStartFailsWithPermissionDenied_ReportsMicrophonePermissionDeniedCode()
    {
        var surface = new SpeechCaptureSurfaceTestSetup();
        SpeechCaptureFailed? publishedFailure = null;

        using var failureSubscription = surface.SubscribeToFailures(failure => publishedFailure = failure);

        surface.SetUpStartFailure(() => new MicrophoneAcquisitionException(MicrophoneAcquisitionFailureCode.PermissionDenied));

        using var controller = surface.CreateController();

        await controller.HandlePressAsync(CancellationToken.None);

        Assert.NotNull(publishedFailure);
        Assert.Equal(SpeechErrorCode.MicrophonePermissionDenied, publishedFailure.ErrorCode);
    }

    [Fact]
    public async Task HandlePressAsync_WhenStartFailsWithDeviceMissing_ReportsMicrophoneUnavailableCode()
    {
        var surface = new SpeechCaptureSurfaceTestSetup();
        SpeechCaptureFailed? publishedFailure = null;

        using var failureSubscription = surface.SubscribeToFailures(failure => publishedFailure = failure);

        surface.SetUpStartFailure(() => new MicrophoneAcquisitionException(MicrophoneAcquisitionFailureCode.DeviceNotFound));

        using var controller = surface.CreateController();

        await controller.HandlePressAsync(CancellationToken.None);

        Assert.NotNull(publishedFailure);
        Assert.Equal(SpeechErrorCode.MicrophoneUnavailable, publishedFailure.ErrorCode);
    }

    [Theory]
    [InlineData("NotAllowedError: Permission denied")]
    [InlineData("NotFoundError: Requested device not found")]
    public async Task HandlePressAsync_WhenUntypedDiagnosticMentionsMicrophoneFailure_DoesNotGuessCode(string message)
    {
        var surface = new SpeechCaptureSurfaceTestSetup();
        SpeechCaptureFailed? publishedFailure = null;

        using var failureSubscription = surface.SubscribeToFailures(failure => publishedFailure = failure);

        surface.SetUpStartFailure(() => new InvalidOperationException(message));

        using var controller = surface.CreateController();

        await controller.HandlePressAsync(CancellationToken.None);

        Assert.NotNull(publishedFailure);
        Assert.Equal(SpeechErrorCode.Unspecified, publishedFailure.ErrorCode);
    }
}
