namespace Sprechen.Speech.App.CaptureRuntime.Services;

/// <summary>
/// Zählt überlappende Earcon-Wiedergaben und meldet ihr gemeinsames Ende,
/// damit die Aufnahme auf Signale warten und deren Nachlauf berücksichtigen kann.
/// </summary>
internal sealed class EarconPlaybackState : IEarconPlaybackState
{
    private readonly PlaybackActivity _activity = new(TimeProvider.System);
    private TaskCompletionSource _idleSignal = CreateCompletedSignal();

    public event Action? PlaybackStateChanged;

    public bool IsPlaying => _activity.IsPlaying;

    public bool IsPlayingOrRecentlyCompleted(TimeSpan cooldown) => _activity.IsPlayingOrRecentlyCompleted(cooldown);

    public Task WaitForIdleAsync(CancellationToken cancellationToken)
    {
        Task task;

        lock (_activity.Gate)
        {
            task = _idleSignal.Task;
        }

        return task.WaitAsync(cancellationToken);
    }

    public void NotifyPlaybackStarted()
    {
        Action? handler;
        lock (_activity.Gate)
        {
            if (_activity.IsIdle)
            {
                _idleSignal = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            }

            _activity.Start();
            handler = PlaybackStateChanged;
        }

        handler?.Invoke();
    }

    public void NotifyPlaybackCompleted()
    {
        TaskCompletionSource? idleSignal = null;
        Action? handler;

        lock (_activity.Gate)
        {
            if (_activity.CompleteActivePlayback())
            {
                _activity.RecordCompletion();
                idleSignal = _idleSignal;
            }

            handler = PlaybackStateChanged;
        }

        handler?.Invoke();
        idleSignal?.TrySetResult();
    }

    private static TaskCompletionSource CreateCompletedSignal()
    {
        var signal = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        signal.TrySetResult();
        return signal;
    }
}
