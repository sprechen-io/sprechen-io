using Microsoft.Extensions.Time.Testing;


namespace Sprechen.Speech.Runtime.Tests.Services;

public sealed class TextToSpeechPlaybackStateTests
{
    [Fact]
    public void IsPlaying_WhenPlaybackStartsAndCompletes_TracksActiveState()
    {
        var state = new TextToSpeechPlaybackState();

        state.NotifyPlaybackStarted();

        Assert.True(state.IsPlaying);

        state.NotifyPlaybackCompleted();

        Assert.False(state.IsPlaying);
    }

    [Fact]
    public void NotifyPlaybackCompleted_WhenAlreadyIdle_RemainsIdle()
    {
        var state = new TextToSpeechPlaybackState();

        state.NotifyPlaybackCompleted();

        Assert.False(state.IsPlaying);
    }

    [Fact]
    public void IsPlayingOrRecentlyCompleted_WhenPlaybackJustCompleted_ReturnsTrue()
    {
        var clock = new FakeTimeProvider();
        var state = new TextToSpeechPlaybackState(clock);
        var cooldown = TimeSpan.FromMilliseconds(50);

        state.NotifyPlaybackStarted();
        state.NotifyPlaybackCompleted();

        clock.Advance(cooldown);
        Assert.True(state.IsPlayingOrRecentlyCompleted(cooldown));

        clock.Advance(TimeSpan.FromTicks(1));
        Assert.False(state.IsPlayingOrRecentlyCompleted(cooldown));
    }

    [Fact]
    public void Notifications_ReadTheClockOnlyAtIdleAndBeforePublishingCompletion()
    {
        var history = new List<string>();
        var clock = new ObservedClock();
        var state = new TextToSpeechPlaybackState(clock);
        clock.OnRead = () => history.Add(state.IsPlaying ? "clock: active" : "clock: idle");
        state.PlaybackStateChanged += () => history.Add(state.IsPlaying ? "event: active" : "event: idle");
        var cooldown = TimeSpan.FromMilliseconds(50);

        Assert.False(state.IsPlayingOrRecentlyCompleted(cooldown));
        state.NotifyPlaybackStarted();
        state.NotifyPlaybackStarted();
        var invalid = Assert.Throws<ArgumentOutOfRangeException>(
            () => state.IsPlayingOrRecentlyCompleted(TimeSpan.FromTicks(-1)));
        Assert.Equal("cooldown", invalid.ParamName);
        state.NotifyPlaybackCompleted();
        Assert.True(state.IsPlayingOrRecentlyCompleted(TimeSpan.Zero));
        state.NotifyPlaybackCompleted();

        clock.UtcNow += cooldown;
        Assert.True(state.IsPlayingOrRecentlyCompleted(cooldown));
        clock.UtcNow += TimeSpan.FromTicks(1);
        Assert.False(state.IsPlayingOrRecentlyCompleted(cooldown));

        state.NotifyPlaybackCompleted();
        Assert.True(state.IsPlayingOrRecentlyCompleted(TimeSpan.Zero));
        Assert.Equal(
            ["event: active", "event: active", "event: active", "clock: idle", "event: idle",
                "clock: idle", "clock: idle", "clock: idle", "event: idle", "clock: idle"],
            history);
    }

    private sealed class ObservedClock : TimeProvider
    {
        public DateTimeOffset UtcNow { get; set; } = DateTimeOffset.UnixEpoch;

        public Action? OnRead { get; set; }

        public override DateTimeOffset GetUtcNow()
        {
            OnRead?.Invoke();
            return UtcNow;
        }
    }
}
