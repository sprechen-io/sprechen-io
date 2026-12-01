using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using Moq;
using Sprechen.Speech.App.Contracts.Evaluation;
using Sprechen.Speech.App.Contracts.Services;
using Sprechen.VoiceAssistant.Orchestration.Dialogs.SpeechAssistant;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.SessionEntryQuestionTestSetup;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

public sealed class SessionEntryQuestionTests
{
    [Fact]
    public async Task AskAsync_CompletesCaptureWarmUpBeforeSpeakingAndRecording()
    {
        var events = new ConcurrentQueue<string>();
        var warmUpCompletion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var questionSpoken = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var setup = new SessionEntryQuestionTestSetup();
        setup.Capture
            .Setup(client => client.EnsureCaptureSessionReadyAsync(It.IsAny<CancellationToken>()))
            .Returns(() =>
            {
                events.Enqueue("warm-up");
                return warmUpCompletion.Task;
            });
        setup.SetUpSilentAnswer(events, questionSpoken.SetResult);
        var question = setup.CreateQuestion(Mock.Of<ILogger>(), CreateNoSpeechTelemetry());

        var answerTask = AskLanguageQuestionAsync(question).AsTask();

        Assert.Equal(["warm-up"], events.ToArray());
        Assert.False(questionSpoken.Task.IsCompleted);
        Assert.False(answerTask.IsCompleted);

        warmUpCompletion.SetResult();
        await questionSpoken.Task.WaitAsync(TimeSpan.FromSeconds(2));
        var answer = await answerTask.WaitAsync(TimeSpan.FromSeconds(2));

        Assert.Equal(SessionEntryAnswer.Silence, answer);
        Assert.Equal(["warm-up", "speak", "record"], events.ToArray());
        setup.Capture.Verify(
            client => client.EnsureCaptureSessionReadyAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AskAsync_WhenCaptureWarmUpHasTransientFailure_StillSpeaksAndRecords(
        bool typedUnavailable)
    {
        var events = new ConcurrentQueue<string>();
        Exception warmUpFailure = typedUnavailable
            ? new MicrophoneAcquisitionException(MicrophoneAcquisitionFailureCode.Unavailable)
            : new InvalidOperationException("microphone start failed");
        await using var setup = new SessionEntryQuestionTestSetup();
        setup.Capture
            .Setup(client => client.EnsureCaptureSessionReadyAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(warmUpFailure);
        setup.SetUpSilentAnswer(events);
        var logger = new Mock<ILogger>(MockBehavior.Strict);
        logger.Setup(candidate => candidate.Log(
            LogLevel.Warning,
            new EventId(3004, "SessionEntryCaptureWarmUpFailed"),
            It.IsAny<It.IsAnyType>(),
            warmUpFailure,
            It.IsAny<Func<It.IsAnyType, Exception?, string>>()));
        var question = setup.CreateQuestion(logger.Object, CreateNoSpeechTelemetry());

        var answer = await AskLanguageQuestionAsync(question);

        Assert.Equal(SessionEntryAnswer.Silence, answer);
        Assert.Equal(["speak", "record"], events.ToArray());
        logger.VerifyAll();
        setup.Capture.VerifyAll();
    }

    [Theory]
    [InlineData(MicrophoneAcquisitionFailureCode.DeviceNotFound)]
    [InlineData(MicrophoneAcquisitionFailureCode.PermissionDenied)]
    public async Task AskAsync_WhenCaptureIsPermanentlyUnavailable_DoesNotAskOrListen(
        MicrophoneAcquisitionFailureCode failureCode)
    {
        var captureFailure = new MicrophoneAcquisitionException(failureCode);
        await using var setup = new SessionEntryQuestionTestSetup();
        setup.Capture
            .Setup(client => client.EnsureCaptureSessionReadyAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(captureFailure);
        var question = setup.CreateQuestion(Mock.Of<ILogger>(), Mock.Of<IEvaluationSessionTelemetry>());

        var thrown = await Assert.ThrowsAsync<MicrophoneAcquisitionException>(
            () => AskLanguageQuestionAsync(question).AsTask());

        Assert.Same(captureFailure, thrown);
        setup.Capture.VerifyAll();
        setup.TextToSpeech.VerifyNoOtherCalls();
        setup.ModeAwareCapture.VerifyNoOtherCalls();
    }
}
