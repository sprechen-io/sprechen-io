using Bunit;
using Microsoft.Extensions.Logging.Abstractions;

namespace Sprechen.Speech.Runtime.Tests.Services;

[Collection(nameof(SpeechCaptureSessionCoordinatorTestCollection))]
public sealed class SpeechCaptureSessionCompletionTests : TestContext
{
    [Fact]
    public async Task SessionCompletion_IsPublishedBeforeTheTerminalCallback()
    {
        var recorder = new ControlledMicrophoneRecorder();
        var coordinator = new SpeechCaptureSessionCoordinator(
            recorder,
            new InMemorySpeechSampleRing(maxLookbackMs: 5_000),
            new SpeechAudioMimeTypeResolver(),
            NullLogger<SpeechCaptureSessionCoordinator>.Instance);
        SpeechCaptureSessionHandle handle = default;
        var callbackObservedCompletion = new TaskCompletionSource<bool>(
            TaskCreationOptions.RunContinuationsAsynchronously);

        try
        {
            handle = await coordinator.EnsureSessionStartedAsync(
                static (_, _) => Task.CompletedTask,
                _ => callbackObservedCompletion.TrySetResult(handle.Completion.IsCompleted),
                CancellationToken.None);

            recorder.CompleteRecording();

            Assert.True(await callbackObservedCompletion.Task.WaitAsync(TimeSpan.FromSeconds(2)));
            Assert.True(handle.Completion.IsCompleted);
        }
        finally
        {
            await coordinator.StopAsync(static _ => { }, CancellationToken.None);
            coordinator.Dispose();
        }
    }

    [Fact]
    public async Task ReplacementSession_WaitsUntilThePreviousTerminalCallbackHasFinished()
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
                static (_, _) => Task.CompletedTask,
                _ =>
                {
                    callbackEntered.TrySetResult();
                    releaseCallback.Task.GetAwaiter().GetResult();
                },
                CancellationToken.None);

            recorder.CompleteRecording();
            await callbackEntered.Task.WaitAsync(TimeSpan.FromSeconds(2));
            Assert.True(first.Completion.IsCompleted);

            var replacement = coordinator.EnsureSessionStartedAsync(
                static (_, _) => Task.CompletedTask,
                static _ => { },
                CancellationToken.None);
            await Task.Delay(50);

            Assert.False(replacement.IsCompleted);
            Assert.Equal(1, recorder.StartCallCount);

            releaseCallback.TrySetResult();
            var second = await replacement.WaitAsync(TimeSpan.FromSeconds(2));

            Assert.False(second.Completion.IsCompleted);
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
    public async Task RecordingCompletion_IsPublishedWhileAnEarlierChunkCallbackStillRuns()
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
            Assert.False(first.Completion.IsCompleted);

            var replacement = coordinator.EnsureSessionStartedAsync(
                static (_, _) => Task.CompletedTask,
                static _ => { },
                CancellationToken.None);
            await Task.Delay(50);
            Assert.False(replacement.IsCompleted);
            Assert.Equal(1, recorder.StartCallCount);

            releaseCallback.TrySetResult();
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
