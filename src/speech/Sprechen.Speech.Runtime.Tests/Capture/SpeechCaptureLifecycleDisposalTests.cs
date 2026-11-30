using Moq;
using Sprechen.Speech.Runtime.Tests.Services;
using static Sprechen.Speech.Runtime.Tests.Capture.CaptureLifecycleTestSetup;

namespace Sprechen.Speech.Runtime.Tests.Capture;

public sealed class SpeechCaptureLifecycleDisposalTests
{
    [Fact]
    public async Task DisposeAsync_CancelsPendingAccessBeforeStartingTerminalRelease()
    {
        var recorder = new Mock<IMicrophoneRecorder>(MockBehavior.Strict);
        recorder
            .Setup(candidate => candidate.RequestAccessAsync(It.IsAny<CancellationToken>()))
            .Returns((CancellationToken token) => Task.Delay(Timeout.InfiniteTimeSpan, token));
        recorder
            .Setup(candidate => candidate.ReleaseAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        var lifecycle = CreateLifecycle(recorder.Object, TimeSpan.FromSeconds(30));

        var access = lifecycle.RequestMicrophoneAccessAsync(CancellationToken.None);
        await Task.Yield();
        await lifecycle.DisposeAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(2));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => access);
        recorder.Verify(candidate => candidate.ReleaseAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task DisposeAsync_DuringPendingBrowserAcquisition_TimesOutWhileOwnerCleanupContinues()
    {
        var watchdog = TimeSpan.FromSeconds(7);
        var jsRuntime = new ControlledMicrophoneLifecycleJsRuntime();
        jsRuntime.HoldBrowserRelease();
        var recorder = MicrophoneTestRecorder.CreateWithPausedBrowserClock(jsRuntime);
        var lifecycle = CreateLifecycle(recorder, TimeSpan.FromSeconds(30));
        var access = lifecycle.RequestMicrophoneAccessAsync(CancellationToken.None);

        try
        {
            await jsRuntime.WaitForAcquisitionAsync().WaitAsync(watchdog);
            var timeout = await Assert.ThrowsAsync<TimeoutException>(() =>
                lifecycle.DisposeAsync().AsTask().WaitAsync(watchdog));
            Assert.Equal("Microphone lifecycle disposal timed out while cleanup continues.", timeout.Message);
            Assert.IsAssignableFrom<OperationCanceledException>(timeout.InnerException);
            Assert.Equal(0, jsRuntime.ReleaseCallCount);

            jsRuntime.CompleteAcquisition();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => access.WaitAsync(watchdog));
            await jsRuntime.WaitForBrowserReleaseAsync().WaitAsync(watchdog);

            var retry = lifecycle.DisposeAsync().AsTask();
            Assert.False(retry.IsCompleted);
            jsRuntime.CompleteBrowserRelease();

            await retry.WaitAsync(watchdog);
            Assert.Equal(1, jsRuntime.ReleaseCallCount);
        }
        finally
        {
            jsRuntime.CompleteAcquisition();
            jsRuntime.CompleteBrowserRelease();
        }
    }

    [Fact]
    public async Task DisposeAsync_WhenReleaseFailsTwice_RemainsRetryable()
    {
        var recorder = new Mock<IMicrophoneRecorder>(MockBehavior.Strict);
        recorder
            .Setup(candidate => candidate.ReleaseAsync(It.IsAny<CancellationToken>()))
            .Returns(() => recorder.Invocations.Count(invocation => invocation.Method.Name == nameof(IMicrophoneRecorder.ReleaseAsync)) switch
            {
                <= 2 => Task.FromException(new InvalidOperationException("release failed")),
                _ => Task.CompletedTask
            });
        var lifecycle = CreateLifecycle(recorder.Object, TimeSpan.FromSeconds(30));

        await Assert.ThrowsAsync<AggregateException>(() => lifecycle.DisposeAsync().AsTask());
        await lifecycle.DisposeAsync();

        recorder.Verify(candidate => candidate.ReleaseAsync(It.IsAny<CancellationToken>()), Times.Exactly(3));
    }

    [Fact]
    public async Task DisposeAsync_RacingQueuedLeaseRelease_DoesNotThrow()
    {
        for (var iteration = 0; iteration < 500; iteration++)
        {
            var (recorder, disconnectStarted, continueDisconnect) = CreateRecorderWithBlockedStop();
            var lifecycle = CreateLifecycle(recorder, TimeSpan.FromSeconds(30));
            var lease = await lifecycle.AcquireAsync(CancellationToken.None);

            var lifecycleDispose = lifecycle.DisposeAsync().AsTask();
            await disconnectStarted.WaitAsync(TimeSpan.FromSeconds(2));
            var leaseDispose = lease.DisposeAsync().AsTask();
            continueDisconnect.TrySetResult();

            await Task.WhenAll(lifecycleDispose, leaseDispose).WaitAsync(TimeSpan.FromSeconds(2));
        }
    }

    [Fact]
    public async Task DisposeAsync_WithQueuedPause_DoesNotOutliveSessionCoordinator()
    {
        var firstStopEntered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var continueFirstStop = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var secondReleaseEntered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var continueSecondRelease = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var recording = CreatePcmRecordingMock();
        recording.Setup(candidate => candidate.DisposeAsync()).Returns(async () =>
        {
            firstStopEntered.TrySetResult();
            await continueFirstStop.Task.ConfigureAwait(false);
        });
        var releaseCallCount = 0;
        var recorder = CreateRecorderMock(recording.Object);
        recorder.Setup(candidate => candidate.ReleaseAsync(It.IsAny<CancellationToken>())).Returns(async () =>
        {
            if (Interlocked.Increment(ref releaseCallCount) == 2)
            {
                secondReleaseEntered.TrySetResult();
                await continueSecondRelease.Task.ConfigureAwait(false);
            }
        });
        var setup = CreateLifecycleWithCoordinators(recorder.Object, TimeSpan.FromSeconds(30));
        using var activeCaptureCoordinator = setup.ActiveCaptureCoordinator;
        using var sessionCoordinator = setup.SessionCoordinator;
        var lifecycle = setup.Lifecycle;
        var lease = await lifecycle.AcquireAsync(CancellationToken.None);

        var dispose = lifecycle.DisposeAsync().AsTask();
        await firstStopEntered.Task.WaitAsync(TimeSpan.FromSeconds(2));
        var pause = lifecycle.PauseAsync(CancellationToken.None);
        continueFirstStop.TrySetResult();
        await dispose.WaitAsync(TimeSpan.FromSeconds(2));

        await Task.WhenAny(pause, secondReleaseEntered.Task).WaitAsync(TimeSpan.FromSeconds(2));

        sessionCoordinator.Dispose();
        continueSecondRelease.TrySetResult();

        await pause.WaitAsync(TimeSpan.FromSeconds(2));
        await lease.DisposeAsync();
    }
}
