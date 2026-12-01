using Bunit;
using static Sprechen.Speech.Runtime.Tests.Services.SpeechCaptureSessionCoordinatorTestSetup;

namespace Sprechen.Speech.Runtime.Tests.Services;

[Collection(nameof(SpeechCaptureSessionCoordinatorTestCollection))]
public sealed class SpeechCaptureSessionCompletionTests : TestContext
{
    [Fact]
    public async Task SessionCompletion_IsPublishedBeforeTheTerminalCallback()
    {
        await using var session = new SpeechCaptureSessionCoordinatorTestSetup();
        SpeechCaptureSessionHandle handle = default;
        var callbackObservedCompletion = new TaskCompletionSource<bool>(
            TaskCreationOptions.RunContinuationsAsynchronously);

        handle = await session.StartSessionAsync(
            _ => callbackObservedCompletion.TrySetResult(handle.Completion.IsCompleted));

        session.Recorder.CompleteRecording();

        Assert.True(await callbackObservedCompletion.Task.WaitAsync(SessionWaitTimeout));
        Assert.True(handle.Completion.IsCompleted);
    }

    [Fact]
    public async Task ReplacementSession_WaitsUntilThePreviousTerminalCallbackHasFinished()
    {
        await using var session = new SpeechCaptureSessionCoordinatorTestSetup();

        var first = await session.StartSessionAsync(session.BlockTerminalCallback);

        session.Recorder.CompleteRecording();
        await session.WaitForCallbackAsync();
        Assert.True(first.Completion.IsCompleted);

        var replacement = session.StartSessionAsync(CancellationToken.None);
        await Task.Delay(50);

        Assert.False(replacement.IsCompleted);
        Assert.Equal(1, session.Recorder.StartCallCount);

        session.ReleaseCallback();
        var second = await replacement.WaitAsync(SessionWaitTimeout);

        Assert.False(second.Completion.IsCompleted);
        Assert.Equal(2, session.Recorder.StartCallCount);
    }

    [Fact]
    public async Task RecordingCompletion_IsPublishedWhileAnEarlierChunkCallbackStillRuns()
    {
        await using var session = new SpeechCaptureSessionCoordinatorTestSetup();

        var first = await session.StartWithBlockedChunkCallbackAsync();
        session.Recorder.CompleteRecording();

        Assert.True(first.RecordingCompletion.IsCompleted);
        Assert.False(first.Completion.IsCompleted);

        var replacement = session.StartSessionAsync(CancellationToken.None);
        await Task.Delay(50);
        Assert.False(replacement.IsCompleted);
        Assert.Equal(1, session.Recorder.StartCallCount);

        session.ReleaseCallback();
        var second = await replacement.WaitAsync(SessionWaitTimeout);

        Assert.False(second.RecordingCompletion.IsCompleted);
        Assert.Equal(2, session.Recorder.StartCallCount);
    }
}
