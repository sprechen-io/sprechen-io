using Bunit;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Sprechen.Speech.Runtime.Tests.Services;

[Collection(nameof(SpeechCaptureSessionCoordinatorTestCollection))]
public sealed class SpeechCaptureSessionShutdownTests : TestContext
{
    [Fact]
    public async Task Dispose_DuringMicrophoneRelease_DoesNotPoisonTheInFlightCleanup()
    {
        var releaseEntered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var continueRelease = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var recorder = new Mock<IMicrophoneRecorder>(MockBehavior.Strict);
        recorder
            .Setup(candidate => candidate.ReleaseAsync(It.IsAny<CancellationToken>()))
            .Returns(async () =>
            {
                releaseEntered.TrySetResult();
                await continueRelease.Task.ConfigureAwait(false);
            });
        var coordinator = new SpeechCaptureSessionCoordinator(
            recorder.Object,
            new InMemorySpeechSampleRing(maxLookbackMs: 5_000),
            new SpeechAudioMimeTypeResolver(),
            NullLogger<SpeechCaptureSessionCoordinator>.Instance);

        var release = coordinator.ReleaseMicrophoneAsync(CancellationToken.None);
        await releaseEntered.Task.WaitAsync(TimeSpan.FromSeconds(2));
        coordinator.Dispose();
        continueRelease.TrySetResult();

        await release.WaitAsync(TimeSpan.FromSeconds(2));
    }

    [Fact]
    public async Task StopAsync_AfterCancelledReplacement_WaitsForRetainedPumpShutdown()
    {
        var recorder = new ControlledMicrophoneRecorder();
        var coordinator = new SpeechCaptureSessionCoordinator(
            recorder,
            new InMemorySpeechSampleRing(maxLookbackMs: 5_000),
            new SpeechAudioMimeTypeResolver(),
            NullLogger<SpeechCaptureSessionCoordinator>.Instance);
        var callbackEntered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseCallback = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Task? stop = null;

        try
        {
            await coordinator.EnsureSessionStartedAsync(
                async (_, _) =>
                {
                    callbackEntered.TrySetResult();
                    await releaseCallback.Task.ConfigureAwait(false);
                },
                static _ => { },
                CancellationToken.None);

            recorder.PushChunk([1, 2]);
            await callbackEntered.Task.WaitAsync(TimeSpan.FromSeconds(2));
            recorder.CompleteRecording();

            using var replacementCancellation = new CancellationTokenSource();
            var replacement = coordinator.EnsureSessionStartedAsync(
                static (_, _) => Task.CompletedTask,
                static _ => { },
                replacementCancellation.Token);
            await Task.Delay(50);
            replacementCancellation.Cancel();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
                replacement.WaitAsync(TimeSpan.FromSeconds(2)));

            stop = coordinator.StopAsync(static _ => { }, CancellationToken.None);
            await Task.Delay(100);

            Assert.False(stop.IsCompleted);
        }
        finally
        {
            releaseCallback.TrySetResult();
            if (stop is not null)
            {
                await stop.WaitAsync(TimeSpan.FromSeconds(2));
            }

            coordinator.Dispose();
        }
    }
}
