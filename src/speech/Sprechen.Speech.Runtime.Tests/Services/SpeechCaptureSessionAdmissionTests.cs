using Bunit;
using static Sprechen.Speech.Runtime.Tests.Services.SpeechCaptureSessionCoordinatorTestSetup;

namespace Sprechen.Speech.Runtime.Tests.Services;

[Collection(nameof(SpeechCaptureSessionCoordinatorTestCollection))]
public sealed class SpeechCaptureSessionAdmissionTests : TestContext
{
    [Fact]
    public async Task ReplacementSession_WhenPreviousChunkCallbackIsBlocked_HonorsCallerCancellation()
    {
        await using var session = new SpeechCaptureSessionCoordinatorTestSetup();

        var first = await session.StartWithBlockedChunkCallbackAsync();
        session.Recorder.CompleteRecording();
        Assert.True(first.RecordingCompletion.IsCompleted);

        using var replacementCts = new CancellationTokenSource();
        var replacement = session.StartSessionAsync(replacementCts.Token);
        replacementCts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            replacement.WaitAsync(SessionWaitTimeout));
        Assert.Equal(1, session.Recorder.StartCallCount);
        Assert.False(session.IsCallbackReleased);

        var secondReplacement = session.StartSessionAsync(CancellationToken.None);
        await Task.Delay(50);

        Assert.False(secondReplacement.IsCompleted);
        Assert.Equal(1, session.Recorder.StartCallCount);

        session.ReleaseCallback();
        var second = await secondReplacement.WaitAsync(SessionWaitTimeout);
        Assert.False(second.RecordingCompletion.IsCompleted);
        Assert.Equal(2, session.Recorder.StartCallCount);
    }

    [Fact]
    public async Task ReplacementSession_DuringStop_WaitsUntilThePreviousCallbackHasFinished()
    {
        await using var session = new SpeechCaptureSessionCoordinatorTestSetup();

        await session.StartWithBlockedChunkCallbackAsync();

        var stop = session.StopAsync();
        await Task.Delay(50);
        Assert.False(stop.IsCompleted);

        var replacement = session.StartSessionAsync(CancellationToken.None);
        await Task.Delay(50);

        Assert.False(replacement.IsCompleted);
        Assert.Equal(1, session.Recorder.StartCallCount);

        session.ReleaseCallback();
        await stop.WaitAsync(SessionWaitTimeout);
        var second = await replacement.WaitAsync(SessionWaitTimeout);
        Assert.False(second.RecordingCompletion.IsCompleted);
        Assert.Equal(2, session.Recorder.StartCallCount);
    }
}
