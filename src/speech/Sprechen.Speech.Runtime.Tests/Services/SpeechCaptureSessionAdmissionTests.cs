using Bunit;
using Microsoft.Extensions.Logging.Abstractions;

namespace Sprechen.Speech.Runtime.Tests.Services;

[Collection(nameof(SpeechCaptureSessionCoordinatorTestCollection))]
public sealed class SpeechCaptureSessionAdmissionTests : TestContext
{
    [Fact]
    public async Task ReplacementSession_WhenPreviousChunkCallbackIsBlocked_HonorsCallerCancellation()
    {
        var recorder = new ControlledMicrophoneRecorder();
        var coordinator = new SpeechCaptureSessionCoordinator(
            recorder,
            new InMemorySpeechSampleRing(maxLookbackMs: 5_000),
            new SpeechAudioMimeTypeResolver(),
            NullLogger<SpeechCaptureSessionCoordinator>.Instance);
        var callbackEntered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseCallback = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        try
        {
            var first = await coordinator.EnsureSessionStartedAsync(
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
            Assert.True(first.RecordingCompletion.IsCompleted);

            using var replacementCts = new CancellationTokenSource();
            var replacement = coordinator.EnsureSessionStartedAsync(
                static (_, _) => Task.CompletedTask,
                static _ => { },
                replacementCts.Token);
            replacementCts.Cancel();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
                replacement.WaitAsync(TimeSpan.FromSeconds(2)));
            Assert.Equal(1, recorder.StartCallCount);
            Assert.False(releaseCallback.Task.IsCompleted);

            var secondReplacement = coordinator.EnsureSessionStartedAsync(
                static (_, _) => Task.CompletedTask,
                static _ => { },
                CancellationToken.None);
            await Task.Delay(50);

            Assert.False(secondReplacement.IsCompleted);
            Assert.Equal(1, recorder.StartCallCount);

            releaseCallback.TrySetResult();
            var second = await secondReplacement.WaitAsync(TimeSpan.FromSeconds(2));
            Assert.False(second.RecordingCompletion.IsCompleted);
            Assert.Equal(2, recorder.StartCallCount);
        }
        finally
        {
            releaseCallback.TrySetResult();
            await coordinator.StopAsync(static _ => { }, CancellationToken.None);
            coordinator.Dispose();
        }
    }

    [Fact]
    public async Task ReplacementSession_DuringStop_WaitsUntilThePreviousCallbackHasFinished()
    {
        var recorder = new ControlledMicrophoneRecorder();
        var coordinator = new SpeechCaptureSessionCoordinator(
            recorder,
            new InMemorySpeechSampleRing(maxLookbackMs: 5_000),
            new SpeechAudioMimeTypeResolver(),
            NullLogger<SpeechCaptureSessionCoordinator>.Instance);
        var callbackEntered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseCallback = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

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

            var stop = coordinator.StopAsync(static _ => { }, CancellationToken.None);
            await Task.Delay(50);
            Assert.False(stop.IsCompleted);

            var replacement = coordinator.EnsureSessionStartedAsync(
                static (_, _) => Task.CompletedTask,
                static _ => { },
                CancellationToken.None);
            await Task.Delay(50);

            Assert.False(replacement.IsCompleted);
            Assert.Equal(1, recorder.StartCallCount);

            releaseCallback.TrySetResult();
            await stop.WaitAsync(TimeSpan.FromSeconds(2));
            var second = await replacement.WaitAsync(TimeSpan.FromSeconds(2));
            Assert.False(second.RecordingCompletion.IsCompleted);
            Assert.Equal(2, recorder.StartCallCount);
        }
        finally
        {
            releaseCallback.TrySetResult();
            await coordinator.StopAsync(static _ => { }, CancellationToken.None);
            coordinator.Dispose();
        }
    }
}
