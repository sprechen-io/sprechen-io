using Microsoft.Extensions.Logging;

namespace Sprechen.Speech.App.BrowserInfrastructure.Services;

/// <summary>
/// Beobachtet Sprachausgabe und Earcons gemeinsam, damit überlappende Wiedergabe
/// die Mikrofonfreigabe nicht verfrüht auslöst. Bei HardOff wird zu Wiedergabebeginn
/// die Sperre angefordert und erst nach Ende beider Quellen wieder geöffnet.
/// </summary>
internal sealed class MicGateLifecycleObserver : IMicGateState, IDisposable
{
    private readonly PlaybackSubscription _playback;
    private readonly GateTransitions _state = new();
    private readonly IMicGatePolicyResolver _policyResolver;
    private readonly IMicGateBrowserBridge _browserBridge;
    private readonly ILogger<MicGateLifecycleObserver> _logger;
    private readonly object _gate = new();
    private readonly CancellationTokenSource _disposeCancellation = new();
    private bool _disposed;

    public MicGateLifecycleObserver(
        ITextToSpeechPlaybackState ttsState,
        IEarconPlaybackState earconState,
        IMicGatePolicyResolver policyResolver,
        IMicGateBrowserBridge browserBridge,
        ILogger<MicGateLifecycleObserver> logger)
    {
        _playback = new PlaybackSubscription(
            ttsState ?? throw new ArgumentNullException(nameof(ttsState)),
            earconState ?? throw new ArgumentNullException(nameof(earconState)),
            OnPlaybackStateChanged);
        _policyResolver = policyResolver ?? throw new ArgumentNullException(nameof(policyResolver));
        _browserBridge = browserBridge ?? throw new ArgumentNullException(nameof(browserBridge));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        _playback.Subscribe();
    }

    public bool IsHardOff
    {
        get
        {
            lock (_gate)
            {
                return _state.IsHardOff;
            }
        }
    }

    public ValueTask WaitUntilOpenAsync(CancellationToken cancellationToken)
    {
        Task pending;
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            if (!_state.IsHardOff)
            {
                return ValueTask.CompletedTask;
            }

            pending = _state.GetOrCreateOpenWaiters().Task;
        }

        return new ValueTask(pending.WaitAsync(cancellationToken));
    }

    private void OnPlaybackStateChanged()
    {
        (bool Enabled, long Version)? publication;

        lock (_gate)
        {
            if (_disposed)
            {
                return;
            }

            publication = _state.ObservePlayback(_playback.IsPlaying, _policyResolver.GetPolicy());
        }

        if (publication is { } desired)
        {
            _ = PublishDesiredStateAsync(desired.Enabled, desired.Version);
        }
    }

    private async Task PublishDesiredStateAsync(bool enabled, long desiredVersion)
    {
        try
        {
            Task publication;
            lock (_gate)
            {
                if (_disposed || !_state.IsCurrentVersion(desiredVersion))
                {
                    return;
                }

                publication = _browserBridge.SetMicGateAsync(enabled, _disposeCancellation.Token);
            }

            await publication.ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "MicGate browser bridge call failed (enabled={Enabled}).", enabled);
            TaskCompletionSource? failedWaiters = null;
            lock (_gate)
            {
                if (!_disposed
                    && !enabled
                    && _state.IsHardOff)
                {
                    // Ein fehlgeschlagenes Schließen kann die Sitzung vor der Aufnahmebereitschaft
                    // freigeben. Wartende hinter HardOff müssen diesen Abschlussfehler behalten.
                    // Sonst wirkt das spätere Öffnen ohne Sitzung erfolgreich und sie beginnen
                    // eine Aufnahme, die bereits beendet wurde.
                    failedWaiters = _state.GetOrCreateOpenWaiters();
                }
                else if (enabled)
                {
                    failedWaiters = _state.FinishOpen(desiredVersion);
                }
            }

            failedWaiters?.TrySetException(ex);
            return;
        }

        TaskCompletionSource? releaseWaiters;
        lock (_gate)
        {
            releaseWaiters = enabled ? _state.FinishOpen(desiredVersion) : null;
        }

        releaseWaiters?.TrySetResult();
    }

    public void Dispose()
    {
        TaskCompletionSource? disposedWaiters;
        lock (_gate)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            disposedWaiters = _state.Reset();
        }

        _playback.Unsubscribe();
        _disposeCancellation.Cancel();
        disposedWaiters?.TrySetException(new ObjectDisposedException(nameof(MicGateLifecycleObserver)));
    }

    private sealed class PlaybackSubscription(
        ITextToSpeechPlaybackState ttsState,
        IEarconPlaybackState earconState,
        Action handler)
    {
        private readonly ITextToSpeechPlaybackState _ttsState = ttsState;
        private readonly IEarconPlaybackState _earconState = earconState;
        private readonly Action _handler = handler;

        public bool IsPlaying => _ttsState.IsPlaying || _earconState.IsPlaying;

        public void Subscribe()
        {
            _ttsState.PlaybackStateChanged += _handler;
            _earconState.PlaybackStateChanged += _handler;
        }

        public void Unsubscribe()
        {
            _ttsState.PlaybackStateChanged -= _handler;
            _earconState.PlaybackStateChanged -= _handler;
        }
    }

    // Alle Zugriffe erfolgen unter _gate. Die Task-Abschlüsse erfolgen außerhalb der Sperre.
    private sealed class GateTransitions
    {
        private bool _isAnyPlaying;
        private bool _isHardOff;
        private long _desiredVersion;
        private TaskCompletionSource? _openAgain;

        public bool IsHardOff => _isHardOff;

        public (bool Enabled, long Version)? ObservePlayback(bool nextAnyPlaying, MicGatePolicy policy)
        {
            (bool Enabled, long Version)? desired = null;
            if (nextAnyPlaying && !_isAnyPlaying && policy == MicGatePolicy.HardOff)
            {
                _isHardOff = true;
                desired = (false, ++_desiredVersion);
            }
            else if (!nextAnyPlaying && _isAnyPlaying && _isHardOff)
            {
                desired = (true, ++_desiredVersion);
            }

            _isAnyPlaying = nextAnyPlaying;
            return desired;
        }

        public bool IsCurrentVersion(long version) => version == _desiredVersion;

        public TaskCompletionSource GetOrCreateOpenWaiters()
            => _openAgain ??= new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        public TaskCompletionSource? FinishOpen(long version)
        {
            if (!IsCurrentVersion(version) || _isAnyPlaying || !_isHardOff)
            {
                return null;
            }

            _isHardOff = false;
            return TakeOpenWaiters();
        }

        public TaskCompletionSource? Reset()
        {
            _desiredVersion++;
            _isAnyPlaying = false;
            _isHardOff = false;
            return TakeOpenWaiters();
        }

        private TaskCompletionSource? TakeOpenWaiters()
        {
            var waiters = _openAgain;
            _openAgain = null;
            return waiters;
        }
    }
}
