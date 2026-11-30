using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using Sprechen.Speech.Runtime.Tests.Services;
using Sprechen.Speech.Runtime.Tests.TestDoubles;
using static Sprechen.Speech.Runtime.Tests.Capture.CaptureLifecycleTestSetup;

namespace Sprechen.Speech.Runtime.Tests.Capture;

public sealed class SpeechCaptureTerminalReleaseTests
{
    [Fact]
    public async Task StopAsync_WithCancelledCaller_StillStartsTerminalRelease()
    {
        var stopEntered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var continueStop = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var recorder = new ControlledMicrophoneRecorder(beforeStopCompletesAsync: async () =>
        {
            stopEntered.TrySetResult();
            await continueStop.Task.ConfigureAwait(false);
        });
        await using var lifecycle = CreateLifecycle(recorder, TimeSpan.FromSeconds(30));
        await using var lease = await lifecycle.AcquireAsync(CancellationToken.None);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        var stop = lifecycle.StopAsync(cancellation.Token);
        await stopEntered.Task.WaitAsync(TimeSpan.FromSeconds(2));
        try
        {
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => stop);
        }
        finally
        {
            continueStop.TrySetResult();
        }

        await WaitUntilAsync(() => recorder.ReleaseCallCount == 1, TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task StopAsync_WhenBrowserDisconnectCancels_StillCompletesTerminalRelease()
    {
        var recording = new Mock<IMicrophoneRecording>(MockBehavior.Strict);
        recording.SetupGet(candidate => candidate.Completion).Returns(Task.CompletedTask);
        recording.SetupGet(candidate => candidate.MimeType).Returns("audio/pcm");
        recording.SetupGet(candidate => candidate.Chunks).Returns(EmptyChunks());
        recording
            .Setup(candidate => candidate.DisposeAsync())
            .Returns(ValueTask.FromException(new OperationCanceledException("browser disconnected")));
        var recorder = new Mock<IMicrophoneRecorder>(MockBehavior.Strict);
        recorder
            .Setup(candidate => candidate.RequestAccessAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        recorder
            .Setup(candidate => candidate.StartAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(recording.Object);
        recorder
            .Setup(candidate => candidate.ReleaseAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        await using var lifecycle = CreateLifecycle(recorder.Object, TimeSpan.FromSeconds(30));

        await using (await lifecycle.AcquireAsync(CancellationToken.None))
        {
        }

        await lifecycle.StopAsync(CancellationToken.None);

        recorder.Verify(candidate => candidate.ReleaseAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task StopAsync_SerializesNewAcquireThroughConfirmedTerminalRelease()
    {
        var disconnectStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var continueDisconnect = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var recorder = new ControlledMicrophoneRecorder(
            beforeStopCompletesAsync: async () =>
            {
                disconnectStarted.TrySetResult();
                await continueDisconnect.Task.ConfigureAwait(false);
            });
        await using var lifecycle = CreateLifecycle(recorder, TimeSpan.FromSeconds(30));
        await using var firstLease = await lifecycle.AcquireAsync(CancellationToken.None);

        var stop = lifecycle.StopAsync(CancellationToken.None);
        await disconnectStarted.Task.WaitAsync(TimeSpan.FromSeconds(2));
        var reacquire = lifecycle.AcquireAsync(CancellationToken.None);

        await Task.Delay(50);
        Assert.False(reacquire.IsCompleted);

        continueDisconnect.TrySetResult();
        await stop.WaitAsync(TimeSpan.FromSeconds(2));
        await using var secondLease = await reacquire.WaitAsync(TimeSpan.FromSeconds(2));

        Assert.Equal(2, recorder.StartCallCount);
        Assert.Equal(1, recorder.ReleaseCallCount);
    }
}
