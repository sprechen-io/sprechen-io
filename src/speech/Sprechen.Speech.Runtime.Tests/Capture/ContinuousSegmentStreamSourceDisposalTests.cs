using Moq;
using static Sprechen.Speech.Runtime.Tests.Capture.ContinuousSegmentStreamSourceTestSetup;

namespace Sprechen.Speech.Runtime.Tests.Capture;

[Collection(nameof(ContinuousSegmentStreamSourceTests))]
public sealed class ContinuousSegmentStreamSourceDisposalTests
{
    [Fact]
    public async Task DisposeAsync_ReleasesListeningLeaseAndAllowsIdleShutdown()
    {
        var recorder = new ControlledMicrophoneRecorder();
        var (source, lifecycle) = CreateSubject(recorder, TimeSpan.FromMilliseconds(100));

        await using var cleanup = new AsyncCleanup(() => lifecycle.DisposeAsync());

        await source.BeginListeningAsync(SpeechCaptureMode.ActivationListening, CancellationToken.None);

        await source.DisposeAsync();

        for (var attempt = 0; attempt < 100 && recorder.StopCallCount == 0; attempt++)
        {
            await Task.Delay(25);
        }

        Assert.Equal(1, recorder.StartCallCount);
        Assert.True(
            recorder.StopCallCount > 0,
            "Disposing the wake-listening segment source should release its listening lease so the local session can idle-stop.");
    }

    [Fact]
    public async Task DisposeAsync_WhenBeginListeningIsQueued_RejectsQueuedBeginWithoutLeakingItsLease()
    {
        var requestEntered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var continueRequest = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var recording = new Mock<IMicrophoneRecording>(MockBehavior.Strict);
        recording.SetupGet(candidate => candidate.MimeType).Returns("audio/pcm");
        recording.SetupGet(candidate => candidate.Chunks).Returns(CaptureLifecycleTestSetup.EmptyChunks());
        recording.SetupGet(candidate => candidate.Completion).Returns(Task.CompletedTask);
        recording.Setup(candidate => candidate.DisposeAsync()).Returns(ValueTask.CompletedTask);
        var recorder = new Mock<IMicrophoneRecorder>(MockBehavior.Strict);
        recorder
            .Setup(candidate => candidate.RequestAccessAsync(It.IsAny<CancellationToken>()))
            .Returns(async (CancellationToken token) =>
            {
                requestEntered.TrySetResult();
                await continueRequest.Task.WaitAsync(token).ConfigureAwait(false);
            });
        recorder
            .Setup(candidate => candidate.StartAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(recording.Object);
        recorder
            .Setup(candidate => candidate.ReleaseAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        var (source, lifecycle) = CreateSubject(recorder.Object, TimeSpan.FromMilliseconds(50));

        await using var cleanup = new AsyncCleanup(() => lifecycle.DisposeAsync());
        var firstBegin = source.BeginListeningAsync(
            SpeechCaptureMode.ActivationListening,
            CancellationToken.None).AsTask();
        await requestEntered.Task.WaitAsync(TimeSpan.FromSeconds(2));

        var queuedCapture = source.CaptureNextSegmentAsync(CancellationToken.None);
        var dispose = source.DisposeAsync().AsTask();
        var queuedBegin = source.BeginListeningAsync(
            SpeechCaptureMode.ActivationListening,
            CancellationToken.None).AsTask();

        await dispose.WaitAsync(TimeSpan.FromSeconds(2));
        await Assert.ThrowsAsync<ObjectDisposedException>(() =>
            firstBegin.WaitAsync(TimeSpan.FromSeconds(2)));
        await Assert.ThrowsAsync<ObjectDisposedException>(() =>
            queuedBegin.WaitAsync(TimeSpan.FromSeconds(2)));
        await Assert.ThrowsAsync<ObjectDisposedException>(() =>
            queuedCapture.WaitAsync(TimeSpan.FromSeconds(2)));
        recorder.Verify(candidate => candidate.StartAsync(It.IsAny<CancellationToken>()), Times.Never);
        recorder.Verify(candidate => candidate.ReleaseAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task DisposeAsync_WhenReplacementStartIsBlocked_CancelsCaptureAndDoesNotHang()
    {
        var replacementEntered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var recorder = new ControlledMicrophoneRecorder(
            beforeStartCompletesAsync: async (startCall, token) =>
            {
                if (startCall == 2)
                {
                    replacementEntered.TrySetResult();
                    await Task.Delay(Timeout.InfiniteTimeSpan, token).ConfigureAwait(false);
                }
            });
        var (source, lifecycle) = CreateSubject(recorder, TimeSpan.FromSeconds(30));

        await using var cleanup = new AsyncCleanup(() => lifecycle.DisposeAsync());
        await source.BeginListeningAsync(SpeechCaptureMode.ActivationListening, CancellationToken.None);
        recorder.CompleteRecording();

        var capture = source.CaptureNextSegmentAsync(CancellationToken.None);
        await replacementEntered.Task.WaitAsync(TimeSpan.FromSeconds(2));
        var dispose = source.DisposeAsync().AsTask();

        await dispose.WaitAsync(TimeSpan.FromSeconds(2));
        await Assert.ThrowsAsync<ObjectDisposedException>(() =>
            capture.WaitAsync(TimeSpan.FromSeconds(2)));
    }

    [Fact]
    public async Task DisposeAsync_JoinsArmedCaptureBeforeCoordinatorDependencyIsDisposed()
    {
        var recorder = new ControlledMicrophoneRecorder();
        var browserDebugConsole = new InMemoryBrowserDebugConsole();
        await browserDebugConsole.SetEnabledAsync(true, CancellationToken.None);
        var (source, lifecycle, coordinator) = CreateSubjectWithCoordinator(
            recorder,
            TimeSpan.FromSeconds(30),
            browserDebugConsole);

        await using var cleanup = new AsyncCleanup(() => lifecycle.DisposeAsync());
        await source.BeginListeningAsync(SpeechCaptureMode.ActivationListening, CancellationToken.None);
        var capture = source.CaptureNextSegmentAsync(CancellationToken.None);
        await browserDebugConsole.WaitForEntryAsync(
            "speech-capture: capture armed mode=ActivationListening startContext=CleanListening",
            TimeSpan.FromSeconds(2));

        await source.DisposeAsync();
        coordinator.Dispose();

        var exception = await Assert.ThrowsAsync<ObjectDisposedException>(() =>
            capture.WaitAsync(TimeSpan.FromSeconds(2)));
        Assert.Equal(nameof(ContinuousSegmentStreamSource), exception.ObjectName);
    }

    [Fact]
    public async Task DisposeAsync_ConcurrentCallersAwaitTheSameCleanup()
    {
        var settingStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var settingResult = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        var settings = new Mock<ISpeechCaptureSilenceDebounceSettings>(MockBehavior.Strict);
        settings.Setup(owner => owner.GetSilenceDebounceMsAsync(It.IsAny<CancellationToken>()))
            .Returns(() =>
            {
                settingStarted.TrySetResult();
                return new ValueTask<int>(settingResult.Task);
            });
        var (source, lifecycle, coordinator) = CreateSubjectWithCoordinator(
            new ControlledMicrophoneRecorder(),
            new SpeechCaptureClientOptions { LocalSessionIdleTimeout = TimeSpan.FromSeconds(30) },
            captureSettings: settings.Object);

        try
        {
            await source.BeginListeningAsync(SpeechCaptureMode.ActivationListening, CancellationToken.None);
            var capture = source.CaptureNextSegmentAsync(CancellationToken.None);
            await settingStarted.Task.WaitAsync(TimeSpan.FromSeconds(2));

            var firstDispose = source.DisposeAsync().AsTask();
            var secondDispose = source.DisposeAsync().AsTask();

            Assert.Same(firstDispose, secondDispose);
            Assert.False(firstDispose.IsCompleted);
            Assert.False(secondDispose.IsCompleted);

            settingResult.TrySetResult(80);
            await Task.WhenAll(firstDispose, secondDispose).WaitAsync(TimeSpan.FromSeconds(2));
            await Assert.ThrowsAsync<ObjectDisposedException>(() =>
                capture.WaitAsync(TimeSpan.FromSeconds(2)));
        }
        finally
        {
            settingResult.TrySetResult(80);
            await source.DisposeAsync();
            await lifecycle.DisposeAsync();
            coordinator.Dispose();
        }
    }

    [Fact]
    public async Task DisposeAsync_WhenCaptureCallbackNeverReturns_ReleasesScopeAfterShutdownBound()
    {
        var settingStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var settingResult = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        var settings = new Mock<ISpeechCaptureSilenceDebounceSettings>(MockBehavior.Strict);
        settings.Setup(owner => owner.GetSilenceDebounceMsAsync(It.IsAny<CancellationToken>()))
            .Returns(() =>
            {
                settingStarted.TrySetResult();
                return new ValueTask<int>(settingResult.Task);
            });
        var captureOptions = new SpeechCaptureClientOptions
        {
            LocalSessionIdleTimeout = TimeSpan.FromSeconds(30),
            ShutdownTimeout = TimeSpan.FromMilliseconds(100),
        };
        var (source, lifecycle, coordinator) = CreateSubjectWithCoordinator(
            new ControlledMicrophoneRecorder(),
            captureOptions,
            captureSettings: settings.Object);

        try
        {
            await source.BeginListeningAsync(SpeechCaptureMode.ActivationListening, CancellationToken.None);
            var capture = source.CaptureNextSegmentAsync(CancellationToken.None);
            await settingStarted.Task.WaitAsync(TimeSpan.FromSeconds(2));

            await source.DisposeAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(1));
            Assert.False(capture.IsCompleted);

            settingResult.TrySetResult(80);
            var exception = await Assert.ThrowsAsync<ObjectDisposedException>(() =>
                capture.WaitAsync(TimeSpan.FromSeconds(2)));
            Assert.Equal(nameof(ContinuousSegmentStreamSource), exception.ObjectName);
        }
        finally
        {
            settingResult.TrySetResult(80);
            await source.DisposeAsync();
            await lifecycle.DisposeAsync();
            coordinator.Dispose();
        }
    }

    [Fact]
    public async Task DisposeAsync_WhenRecorderReleaseNeverReturns_ReleasesScopeAfterShutdownBound()
    {
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var recorder = new ControlledMicrophoneRecorder(
            beforeReleaseCompletesAsync: () => release.Task);
        var captureOptions = new SpeechCaptureClientOptions
        {
            LocalSessionIdleTimeout = TimeSpan.FromSeconds(30),
            ShutdownTimeout = TimeSpan.FromMilliseconds(100),
        };
        var (source, lifecycle, coordinator) = CreateSubjectWithCoordinator(
            recorder,
            captureOptions);

        try
        {
            await source.BeginListeningAsync(SpeechCaptureMode.ActivationListening, CancellationToken.None);
            var stop = lifecycle.StopAsync(CancellationToken.None);
            await WaitUntilAsync(
                () => recorder.ReleaseCallCount == 1,
                TimeSpan.FromSeconds(2));

            await source.DisposeAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(1));

            Assert.Equal(1, recorder.ReleaseCallCount);
            Assert.False(stop.IsCompleted);

            release.TrySetResult();
            await stop.WaitAsync(TimeSpan.FromSeconds(2));
        }
        finally
        {
            release.TrySetResult();
            await lifecycle.DisposeAsync();
            coordinator.Dispose();
        }
    }
}
