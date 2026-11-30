namespace Sprechen.Speech.App.CaptureRuntime.Services;

internal sealed class PlaybackActivity(TimeProvider timeProvider)
{
    private int _activeCount;
    private DateTimeOffset? _lastPlaybackCompletedUtc;

    public object Gate { get; } = new();

    public bool IsPlaying
    {
        get
        {
            lock (Gate)
            {
                return _activeCount > 0;
            }
        }
    }

    public bool IsPlayingOrRecentlyCompleted(TimeSpan cooldown)
    {
        if (cooldown < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(cooldown), cooldown, "Cooldown must be non-negative.");
        }

        lock (Gate)
        {
            if (_activeCount > 0)
            {
                return true;
            }

            return _lastPlaybackCompletedUtc.HasValue
                && timeProvider.GetUtcNow() - _lastPlaybackCompletedUtc.Value <= cooldown;
        }
    }

    // Callers hold Gate so their idle signals and event snapshots follow the same transition.
    public bool IsIdle => _activeCount == 0;

    public void Start() => _activeCount++;

    // True only when a counted playback makes the state idle.
    public bool CompleteActivePlayback() => _activeCount != 0 && --_activeCount == 0;

    public void RecordCompletion() => _lastPlaybackCompletedUtc = timeProvider.GetUtcNow();
}
