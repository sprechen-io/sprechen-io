using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using Sprechen.Speech.Runtime.Tests.Services;
using Sprechen.Speech.Runtime.Tests.TestDoubles;
using static Sprechen.Speech.Runtime.Tests.Capture.CaptureLifecycleTestSetup;

namespace Sprechen.Speech.Runtime.Tests.Capture;

public sealed class SpeechCaptureBlockedCallbackReleaseTests
{
    [Fact]
    public async Task StopAsync_WhenChunkCallbackNeverReturns_ReleasesMicrophoneWhileShutdownFenceIsRetained()
    {
        var recorder = new ControlledMicrophoneRecorder();
        var ring = new InMemorySpeechSampleRing(maxLookbackMs: 5_000);
        var captureOptions = new SpeechCaptureClientOptions
        {
            LocalSessionIdleTimeout = TimeSpan.FromSeconds(30),
        };
        using var activeCaptureCoordinator = new SpeechCaptureActiveCaptureCoordinator(
            new NoOpUserSpeechBargeInHandler(),
            NullLogger<SpeechCaptureActiveCaptureCoordinator>.Instance,
            new NoOpBrowserDebugConsole(),
            CreateSegmenterFactory(captureOptions),
            ring,
            new StubMicGateState(isHardOff: false));
        var dispatcher = new SpeechCaptureChunkDispatcher(activeCaptureCoordinator);
        using var sessionCoordinator = new SpeechCaptureSessionCoordinator(
            recorder,
            ring,
            new SpeechAudioMimeTypeResolver(),
            NullLogger<SpeechCaptureSessionCoordinator>.Instance);
        var lifecycle = new SpeechCaptureLocalSessionLifecycle(
            sessionCoordinator,
            dispatcher,
            Options.Create(captureOptions));
        var callbackEntered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseCallback = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        try
        {
            await sessionCoordinator.RequestMicrophoneAccessAsync(CancellationToken.None);
            await sessionCoordinator.EnsureSessionStartedAsync(
                async (_, _) =>
                {
                    callbackEntered.TrySetResult();
                    await releaseCallback.Task.ConfigureAwait(false);
                },
                static _ => { },
                CancellationToken.None);
            recorder.PushChunk([1, 2]);
            await callbackEntered.Task.WaitAsync(TimeSpan.FromSeconds(2));

            using var callerCancellation = new CancellationTokenSource();
            var stop = lifecycle.StopAsync(callerCancellation.Token);
            await WaitUntilAsync(() => recorder.StopCallCount == 1, TimeSpan.FromSeconds(2));
            callerCancellation.Cancel();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => stop);

            await WaitUntilAsync(() => recorder.ReleaseCallCount == 1, TimeSpan.FromSeconds(2));
            Assert.False(releaseCallback.Task.IsCompleted);
        }
        finally
        {
            releaseCallback.TrySetResult();
            await lifecycle.StopAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(2));
            await lifecycle.DisposeAsync();
        }
    }

    [Fact]
    public async Task StopAsync_WhenReleaseFailsAndChunkCallbackIsBlocked_ReportsFailureBeforeCallbackFenceAndRemainsRetryable()
    {
        var callbackEntered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseCallback = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var recording = ScriptedMicrophoneRecording.Create((candidate, _) =>
        {
            candidate.OnStopped();
            return Task.CompletedTask;
        });
        recording.SetMimeType("audio/pcm");
        var releaseCallCount = 0;
        var recorder = new Mock<IMicrophoneRecorder>(MockBehavior.Strict);
        recorder
            .Setup(candidate => candidate.RequestAccessAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        recorder
            .Setup(candidate => candidate.StartAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(recording);
        recorder
            .Setup(candidate => candidate.ReleaseAsync(It.IsAny<CancellationToken>()))
            .Returns(() => Interlocked.Increment(ref releaseCallCount) == 1
                ? Task.FromException(new InvalidOperationException("release failed"))
                : Task.CompletedTask);
        var ring = new InMemorySpeechSampleRing(maxLookbackMs: 5_000);
        var captureOptions = new SpeechCaptureClientOptions
        {
            LocalSessionIdleTimeout = TimeSpan.FromSeconds(30),
        };
        using var activeCaptureCoordinator = new SpeechCaptureActiveCaptureCoordinator(
            new NoOpUserSpeechBargeInHandler(),
            NullLogger<SpeechCaptureActiveCaptureCoordinator>.Instance,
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
        Task? firstStop = null;
        Task? retry = null;

        try
        {
            await sessionCoordinator.RequestMicrophoneAccessAsync(CancellationToken.None);
            await sessionCoordinator.EnsureSessionStartedAsync(
                async (_, _) =>
                {
                    callbackEntered.TrySetResult();
                    await releaseCallback.Task.ConfigureAwait(false);
                },
                static _ => { },
                CancellationToken.None);
            recording.OnChunk([1, 2]);
            await callbackEntered.Task.WaitAsync(TimeSpan.FromSeconds(2));

            firstStop = lifecycle.StopAsync(CancellationToken.None);
            await WaitUntilAsync(() => Volatile.Read(ref releaseCallCount) == 1, TimeSpan.FromSeconds(2));
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                firstStop.WaitAsync(TimeSpan.FromMilliseconds(500)));

            retry = lifecycle.StopAsync(CancellationToken.None);
            await WaitUntilAsync(() => Volatile.Read(ref releaseCallCount) == 2, TimeSpan.FromSeconds(2));
            Assert.False(retry.IsCompleted);

            releaseCallback.TrySetResult();
            await retry.WaitAsync(TimeSpan.FromSeconds(2));
        }
        finally
        {
            releaseCallback.TrySetResult();
            if (firstStop is not null)
            {
                try
                {
                    await firstStop.WaitAsync(TimeSpan.FromSeconds(2));
                }
                catch (InvalidOperationException)
                {
                }
            }

            if (retry is not null)
            {
                await retry.WaitAsync(TimeSpan.FromSeconds(2));
            }

            await lifecycle.DisposeAsync();
        }
    }
}
