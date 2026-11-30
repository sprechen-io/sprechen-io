namespace Sprechen.Speech.App.CaptureRuntime.Services;

/// <summary>
/// Zählt laufende Sprachausgaben und merkt ihren letzten Abschlusszeitpunkt,
/// damit die Aufnahme überlappende Wiedergabe und deren Nachlauf berücksichtigen kann.
/// </summary>
internal sealed class TextToSpeechPlaybackState : ITextToSpeechPlaybackState
{
    private readonly PlaybackActivity _activity;

    public TextToSpeechPlaybackState()
        : this(TimeProvider.System)
    {
    }

    internal TextToSpeechPlaybackState(TimeProvider timeProvider)
    {
        _activity = new PlaybackActivity(timeProvider ?? throw new ArgumentNullException(nameof(timeProvider)));
    }

    public event Action? PlaybackStateChanged;

    public bool IsPlaying => _activity.IsPlaying;

    public bool IsPlayingOrRecentlyCompleted(TimeSpan cooldown) => _activity.IsPlayingOrRecentlyCompleted(cooldown);

    public void NotifyPlaybackStarted()
    {
        Action? handler;
        lock (_activity.Gate)
        {
            _activity.Start();
            handler = PlaybackStateChanged;
        }

        handler?.Invoke();
    }

    public void NotifyPlaybackCompleted()
    {
        Action? handler;
        lock (_activity.Gate)
        {
            if (_activity.IsIdle || _activity.CompleteActivePlayback())
            {
                _activity.RecordCompletion();
            }

            handler = PlaybackStateChanged;
        }

        handler?.Invoke();
    }
}
