using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using Sprechen.Speech.Runtime.Tests.Services;
using Sprechen.Speech.Runtime.Tests.TestDoubles;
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
            var disconnectStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var continueDisconnect = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var recorder = new ControlledMicrophoneRecorder(
                beforeStopCompletesAsync: async () =>
                {
                    disconnectStarted.TrySetResult();
                    await continueDisconnect.Task.ConfigureAwait(false);
                });
            var lifecycle = CreateLifecycle(recorder, TimeSpan.FromSeconds(30));
            var lease = await lifecycle.AcquireAsync(CancellationToken.None);

            var lifecycleDispose = lifecycle.DisposeAsync().AsTask();
            await disconnectStarted.Task.WaitAsync(TimeSpan.FromSeconds(2));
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
        var recording = new Mock<IMicrophoneRecording>(MockBehavior.Strict);
        recording.SetupGet(candidate => candidate.Completion).Returns(Task.CompletedTask);
        recording.SetupGet(candidate => candidate.MimeType).Returns("audio/pcm");
        recording.SetupGet(candidate => candidate.Chunks).Returns(EmptyChunks());
        recording.Setup(candidate => candidate.DisposeAsync()).Returns(async () =>
        {
            firstStopEntered.TrySetResult();
            await continueFirstStop.Task.ConfigureAwait(false);
        });
        var releaseCallCount = 0;
        var recorder = new Mock<IMicrophoneRecorder>(MockBehavior.Strict);
        recorder
            .Setup(candidate => candidate.RequestAccessAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        recorder
            .Setup(candidate => candidate.StartAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(recording.Object);
        recorder.Setup(candidate => candidate.ReleaseAsync(It.IsAny<CancellationToken>())).Returns(async () =>
        {
            if (Interlocked.Increment(ref releaseCallCount) == 2)
            {
                secondReleaseEntered.TrySetResult();
                await continueSecondRelease.Task.ConfigureAwait(false);
            }
        });
        var ring = new InMemorySpeechSampleRing(maxLookbackMs: 5_000);
        var captureOptions = new SpeechCaptureClientOptions
        {
            LocalSessionIdleTimeout = TimeSpan.FromSeconds(30),
        };
        using var activeCaptureCoordinator = ActiveCaptureCoordinatorTestFactory.Create(
            new NoOpUserSpeechBargeInHandler(),
            new NoOpBrowserDebugConsole(),
            CreateSegmenterFactory(captureOptions),
            ring,
            new StubMicGateState(isHardOff: false));
        using var sessionCoordinator = new SpeechCaptureSessionCoordinator(
            recorder.Object,
            ring,
            new SpeechAudioMimeTypeResolver(),
            NullLogger<SpeechCaptureSessionCoordinator>.Instance);
        var lifecycle = new SpeechCaptureLocalSessionLifecycle(
            sessionCoordinator,
            new SpeechCaptureChunkDispatcher(activeCaptureCoordinator),
            Options.Create(captureOptions));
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
