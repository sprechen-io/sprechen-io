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
}
