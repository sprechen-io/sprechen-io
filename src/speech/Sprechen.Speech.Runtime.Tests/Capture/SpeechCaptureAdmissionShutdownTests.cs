using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using Sprechen.Speech.Runtime.Tests.Services;
using Sprechen.Speech.Runtime.Tests.TestDoubles;
using static Sprechen.Speech.Runtime.Tests.Capture.CaptureLifecycleTestSetup;

namespace Sprechen.Speech.Runtime.Tests.Capture;

public sealed class SpeechCaptureAdmissionShutdownTests
{
    [Fact]
    public async Task StopAsync_BeforeCaptureArms_ReleasesMicrophoneAndCancelsPendingCapture()
    {
        var recorder = new ControlledMicrophoneRecorder();
        var gateEntered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseGate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var micGate = new Mock<IMicGateState>(MockBehavior.Strict);
        micGate.Setup(state => state.WaitUntilOpenAsync(It.IsAny<CancellationToken>()))
            .Returns((CancellationToken _) =>
            {
                gateEntered.TrySetResult();
                return new ValueTask(releaseGate.Task);
            });
        var ring = new InMemorySpeechSampleRing(maxLookbackMs: 5_000);
        var captureOptions = new SpeechCaptureClientOptions
        {
            LocalSessionIdleTimeout = TimeSpan.FromSeconds(30),
        };
        var segmenterFactory = CreateSegmenterFactory(captureOptions);
        using var activeCaptureCoordinator = new SpeechCaptureActiveCaptureCoordinator(
            new NoOpUserSpeechBargeInHandler(),
            NullLogger<SpeechCaptureActiveCaptureCoordinator>.Instance,
            new NoOpBrowserDebugConsole(),
            segmenterFactory,
            ring,
            micGate.Object);
        var dispatcher = new SpeechCaptureChunkDispatcher(activeCaptureCoordinator);
        using var sessionCoordinator = new SpeechCaptureSessionCoordinator(
            recorder,
            ring,
            new SpeechAudioMimeTypeResolver(),
            NullLogger<SpeechCaptureSessionCoordinator>.Instance);
        await using var lifecycle = new SpeechCaptureLocalSessionLifecycle(
            sessionCoordinator,
            dispatcher,
            Options.Create(captureOptions));
        await using var lease = await lifecycle.AcquireAsync(CancellationToken.None);

        Task<CapturedSpeechAudio>? capture = null;

        try
        {
            capture = activeCaptureCoordinator.CaptureAsync(
                SpeechAudioMimeType.Pcm,
                silenceDebounceMs: 200,
                SpeechCaptureStartContext.CleanListening,
                SpeechCaptureModeBehavior.For(SpeechCaptureMode.Listening),
                initialSilenceTimeout: TimeSpan.FromSeconds(30),
                CancellationToken.None);
            await gateEntered.Task.WaitAsync(TimeSpan.FromSeconds(2));

            await lifecycle.StopAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(2));
            Assert.Equal(1, recorder.ReleaseCallCount);
            Assert.False(capture.IsCompleted);

            releaseGate.TrySetResult();
            await Assert.ThrowsAsync<TaskCanceledException>(() => capture.WaitAsync(TimeSpan.FromSeconds(2)));
        }
        finally
        {
            releaseGate.TrySetResult();
            await lifecycle.StopAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(2));
            if (capture is not null)
            {
                try
                {
                    await capture.WaitAsync(TimeSpan.FromSeconds(2));
                }
                catch (OperationCanceledException)
                {
                }
            }
        }
    }

    [Fact]
    public async Task StopAsync_CancelsPendingAccessBeforeWaitingForTheTransitionGate()
    {
        var accessEntered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var accessCalls = 0;
        var recorder = new Mock<IMicrophoneRecorder>(MockBehavior.Strict);
        recorder
            .Setup(candidate => candidate.RequestAccessAsync(It.IsAny<CancellationToken>()))
            .Returns((CancellationToken token) =>
            {
                if (Interlocked.Increment(ref accessCalls) > 1)
                {
                    return Task.CompletedTask;
                }

                accessEntered.TrySetResult();
                return Task.Delay(Timeout.InfiniteTimeSpan, token);
            });
        recorder
            .Setup(candidate => candidate.ReleaseAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        await using var lifecycle = CreateLifecycle(recorder.Object, TimeSpan.FromSeconds(30));

        var access = lifecycle.RequestMicrophoneAccessAsync(CancellationToken.None);
        await accessEntered.Task.WaitAsync(TimeSpan.FromSeconds(2));

        await lifecycle.StopAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(2));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => access);

        await lifecycle.RequestMicrophoneAccessAsync(CancellationToken.None);
        Assert.Equal(2, Volatile.Read(ref accessCalls));
    }

    [Fact]
    public async Task StopAsync_KeepsAdmissionClosedWhileCancellationCallbacksRun()
    {
        var firstAccessEntered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Task? readmittedAccess = null;
        var accessCalls = 0;
        SpeechCaptureLocalSessionLifecycle? lifecycle = null;
        var recorder = new Mock<IMicrophoneRecorder>(MockBehavior.Strict);
        recorder
            .Setup(candidate => candidate.RequestAccessAsync(It.IsAny<CancellationToken>()))
            .Returns((CancellationToken token) =>
            {
                Interlocked.Increment(ref accessCalls);
                token.Register(() =>
                    readmittedAccess = lifecycle!.RequestMicrophoneAccessAsync(CancellationToken.None));
                firstAccessEntered.TrySetResult();
                return Task.Delay(Timeout.InfiniteTimeSpan, token);
            });
        recorder
            .Setup(candidate => candidate.ReleaseAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        lifecycle = CreateLifecycle(recorder.Object, TimeSpan.FromSeconds(30));
        await using var ownedLifecycle = lifecycle;

        var access = lifecycle.RequestMicrophoneAccessAsync(CancellationToken.None);
        await firstAccessEntered.Task.WaitAsync(TimeSpan.FromSeconds(2));

        await lifecycle.StopAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(2));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => access);
        var rejectedReadmission = Assert.IsAssignableFrom<Task>(readmittedAccess);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => rejectedReadmission);
        Assert.Equal(1, Volatile.Read(ref accessCalls));
    }
}
