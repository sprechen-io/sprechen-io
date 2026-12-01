
namespace Sprechen.Speech.Runtime.Tests.Services;

public sealed class EarconPlaybackStateTests
{
    [Fact]
    public void IsPlayingOrRecentlyCompleted_WhenEarconJustCompleted_ReturnsTrue()
    {
        var state = new EarconPlaybackState();

        state.NotifyPlaybackStarted();
        state.NotifyPlaybackCompleted();

        Assert.True(state.IsPlayingOrRecentlyCompleted(TimeSpan.FromMilliseconds(50)));
    }

    [Fact]
    public void IsPlaying_WhenEarconStartsAndStops_TracksActiveState()
    {
        var state = new EarconPlaybackState();

        state.NotifyPlaybackStarted();

        Assert.True(state.IsPlaying);

        state.NotifyPlaybackCompleted();

        Assert.False(state.IsPlaying);
    }

    [Fact]
    public async Task Completion_ReleasesItsOwnIdleWaitersAfterTheCapturedObserversRun()
    {
        var state = new EarconPlaybackState();
        using var cancellation = new CancellationTokenSource();
        using var resumeCompletion = new ManualResetEventSlim();
        var completionObserved = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var timeout = TimeSpan.FromSeconds(5);
        var staleObserverSawPlaying = false;
        state.NotifyPlaybackStarted();
        var firstIdle = state.WaitForIdleAsync(CancellationToken.None);
        var canceledIdle = state.WaitForIdleAsync(cancellation.Token);

        cancellation.Cancel();
        var canceled = await Assert.ThrowsAnyAsync<OperationCanceledException>(() => canceledIdle);
        Assert.Equal(cancellation.Token, canceled.CancellationToken);
        Assert.True(state.IsPlaying);
        Assert.False(firstIdle.IsCompleted);

        void BlockCompletion()
        {
            Assert.False(state.IsPlaying);
            completionObserved.SetResult();
            Assert.True(resumeCompletion.Wait(timeout));
        }

        void ObserveCurrentState() => staleObserverSawPlaying = state.IsPlaying;

        state.PlaybackStateChanged += BlockCompletion;
        state.PlaybackStateChanged += ObserveCurrentState;
        var completion = Task.Run(state.NotifyPlaybackCompleted);
        Task secondIdle;
        try
        {
            await completionObserved.Task.WaitAsync(timeout);
            Assert.False(firstIdle.IsCompleted);
            state.PlaybackStateChanged -= BlockCompletion;
            state.PlaybackStateChanged -= ObserveCurrentState;

            await Task.Run(state.NotifyPlaybackStarted).WaitAsync(timeout);
            Assert.True(state.IsPlaying);
            secondIdle = state.WaitForIdleAsync(CancellationToken.None);
            Assert.False(secondIdle.IsCompleted);
        }
        finally
        {
            resumeCompletion.Set();
        }

        await completion.WaitAsync(timeout);
        await firstIdle.WaitAsync(timeout);
        Assert.True(staleObserverSawPlaying);
        Assert.False(secondIdle.IsCompleted);
        Assert.True(state.IsPlaying);

        state.NotifyPlaybackCompleted();
        await secondIdle.WaitAsync(timeout);
        Assert.False(state.IsPlaying);
    }
}
