using Microsoft.Extensions.Options;

namespace Sprechen.Speech.App.CaptureRuntime.Services;

/// <summary>
/// Koordiniert Erwerb und Freigabe der lokalen Browser-Mikrofonsitzung.
/// Die Sperre verhindert, dass eine neue Aufnahme vor Abschluss der alten Mikrofonfreigabe beginnt.
/// </summary>
internal sealed class SpeechCaptureLocalSessionLifecycle : IAsyncDisposable
{
    private readonly SpeechCaptureSessionCoordinator _sessionCoordinator;
    private readonly SpeechCaptureChunkDispatcher _chunkDispatcher;
    private readonly SpeechCaptureLocalLeaseState _leaseState = new();
    private readonly SpeechCaptureLocalIdleStopFlow _idleStopFlow;
    private readonly SpeechCaptureLocalSessionLifetime _lifetime;

    // Eine erfolgreiche WaitAsync-Anforderung kann noch auf ihre Fortsetzung warten.
    // Die Sperre bleibt nach Shutdown verfügbar, damit die Fortsetzung sie freigeben kann.
    private readonly SemaphoreSlim _gate = new(1, 1);

    public SpeechCaptureLocalSessionLifecycle(
        SpeechCaptureSessionCoordinator sessionCoordinator,
        SpeechCaptureChunkDispatcher chunkDispatcher,
        IOptions<SpeechCaptureClientOptions> captureOptions)
    {
        _sessionCoordinator = sessionCoordinator ?? throw new ArgumentNullException(nameof(sessionCoordinator));
        _chunkDispatcher = chunkDispatcher ?? throw new ArgumentNullException(nameof(chunkDispatcher));
        ArgumentNullException.ThrowIfNull(captureOptions);

        var idleTimeout = captureOptions.Value.LocalSessionIdleTimeout > TimeSpan.Zero
            ? captureOptions.Value.LocalSessionIdleTimeout
            : TimeSpan.FromMinutes(10);
        _lifetime = new SpeechCaptureLocalSessionLifetime(captureOptions.Value.ShutdownTimeout);
        _idleStopFlow = new SpeechCaptureLocalIdleStopFlow(
            idleTimeout,
            CanStopIdleSessionAsync,
            StopIdleSessionAsync);
    }

    public async Task RequestMicrophoneAccessAsync(CancellationToken cancellationToken)
    {
        ThrowIfDisposed();
        using var linkedCts = _lifetime.LinkAdmittedOperation(cancellationToken);
        var operationToken = linkedCts.Token;
        await _gate.WaitAsync(operationToken).ConfigureAwait(false);
        try
        {
            await _sessionCoordinator.RequestMicrophoneAccessAsync(operationToken).ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<SpeechCaptureLocalSessionLease> AcquireAsync(CancellationToken cancellationToken)
    {
        ThrowIfDisposed();

        using var linkedCts = _lifetime.LinkAdmittedOperation(cancellationToken);
        var operationToken = linkedCts.Token;
        await _gate.WaitAsync(operationToken).ConfigureAwait(false);
        try
        {
            _idleStopFlow.Cancel();

            await _sessionCoordinator.RequestMicrophoneAccessAsync(operationToken).ConfigureAwait(false);
            var session = await _sessionCoordinator
                .EnsureSessionStartedAsync(
                    _chunkDispatcher.ProcessChunkAsync,
                    _chunkDispatcher.FailActiveConsumers,
                    operationToken)
                .ConfigureAwait(false);

            var leaseGeneration = _leaseState.Acquire();
            return new SpeechCaptureLocalSessionLease(this, session, leaseGeneration);
        }
        finally
        {
            _gate.Release();
        }
    }

    public Task StopAsync(CancellationToken cancellationToken)
        => _lifetime.StopAsync(StopCoreAsync, cancellationToken);

    public async Task PauseAsync(CancellationToken cancellationToken)
    {
        if (_lifetime.IsDisposed)
        {
            return;
        }

        var pauseTask = PauseCoreAsync();
        await SpeechCaptureLocalSessionLifetime
            .WaitForTerminalOperationAsync(pauseTask, cancellationToken)
            .ConfigureAwait(false);
    }

    private async Task PauseCoreAsync()
    {
        var (canceledOperations, closedOperations) = _lifetime.CloseAdmittedOperations();
        using (canceledOperations)
        {
            await _gate.WaitAsync(CancellationToken.None).ConfigureAwait(false);
            _lifetime.ReopenAdmittedOperations(closedOperations);
            try
            {
                if (_lifetime.IsShuttingDown)
                {
                    return;
                }

                await RunTerminalTransitionUnderGateAsync(CaptureCancellationKind.Paused).ConfigureAwait(false);
            }
            finally
            {
                _gate.Release();
            }
        }
    }

    private async Task StopCoreAsync()
    {
        var (canceledOperations, closedOperations) = _lifetime.CloseAdmittedOperations();
        using (canceledOperations)
        {
            await _gate.WaitAsync(CancellationToken.None).ConfigureAwait(false);
            _lifetime.ReopenAdmittedOperations(closedOperations);
            try
            {
                await RunTerminalTransitionUnderGateAsync(CaptureCancellationKind.Abort).ConfigureAwait(false);
            }
            finally
            {
                _gate.Release();
            }
        }
    }

    private async Task RunTerminalTransitionUnderGateAsync(CaptureCancellationKind cancellationKind)
    {
        _idleStopFlow.Cancel();
        _leaseState.Clear();

        await StopAndReleaseMicrophoneAsync(cancellationKind).ConfigureAwait(false);
    }

    private async Task StopAndReleaseMicrophoneAsync(CaptureCancellationKind cancellationKind)
    {
        var shutdownTask = await _sessionCoordinator
            .StopRecordingAsync(
                ct => _chunkDispatcher.CancelActiveCaptures(cancellationKind, ct),
                CancellationToken.None)
            .ConfigureAwait(false);

        // Die Sperre bis zur Browser-Freigabe halten, damit ein erneuter Erwerb
        // nicht durch die noch ausstehende Freigabe der vorherigen Aufnahme beendet wird.
        await _sessionCoordinator.ReleaseMicrophoneAsync(CancellationToken.None).ConfigureAwait(false);

        // Anwendungscallbacks können nach dem Aufnahmeende noch laufen. Das Mikrofon
        // zuerst freigeben und erst danach auf sie warten. So wird ein Freigabefehler
        // auch bei ausstehenden Callbacks sichtbar und ein weiterer Stop kann es erneut versuchen.
        await _sessionCoordinator
            .WaitForSessionShutdownAsync(shutdownTask, CancellationToken.None)
            .ConfigureAwait(false);
    }

    internal Task ShutdownAsync()
        => _lifetime.ShutdownAsync(StopCoreAsync, _sessionCoordinator.ReleaseMicrophoneAsync, _idleStopFlow.Dispose);

    public ValueTask DisposeAsync() => new(ShutdownAsync());

    internal async Task ReleaseAsync(long generation)
    {
        if (_lifetime.IsDisposed)
        {
            return;
        }

        await _gate.WaitAsync(CancellationToken.None).ConfigureAwait(false);
        try
        {
            if (_leaseState.ReleaseAndIsIdle(generation))
            {
                _idleStopFlow.Start();
            }
        }
        finally
        {
            _gate.Release();
        }
    }

    private void ThrowIfDisposed()
    {
        if (_lifetime.IsDisposed || _lifetime.IsShuttingDown)
        {
            throw new ObjectDisposedException(nameof(SpeechCaptureLocalSessionLifecycle));
        }
    }

    private async Task<bool> CanStopIdleSessionAsync()
    {
        await _gate.WaitAsync(CancellationToken.None).ConfigureAwait(false);
        try
        {
            return !_lifetime.IsDisposed && _leaseState.IsIdle;
        }
        finally
        {
            _gate.Release();
        }
    }

    private Task StopIdleSessionAsync()
    {
        return StopIdleSessionCoreAsync();
    }

    private async Task StopIdleSessionCoreAsync()
    {
        await _gate.WaitAsync(CancellationToken.None).ConfigureAwait(false);
        try
        {
            // Die vorherige Idle-Prüfung kann inzwischen veraltet sein. Unter der
            // Sperre erneut prüfen, damit eine neu erworbene Sitzung erhalten bleibt.
            if (_lifetime.IsDisposed || !_leaseState.IsIdle)
            {
                return;
            }

            _idleStopFlow.Cancel();
            await StopAndReleaseMicrophoneAsync(CaptureCancellationKind.Abort).ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }
    }
}
