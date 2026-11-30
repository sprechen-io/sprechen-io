namespace Sprechen.Speech.App.CaptureRuntime.Services;

/// <summary>
/// Hält die Mikrofonnutzung und die Dispatcher-Anmeldung über mehrere Segmentaufnahmen offen.
/// </summary>
internal sealed class ContinuousSegmentListeningSession
{
    private readonly SpeechCaptureLocalSessionLifecycle _localSessionLifecycle;
    private readonly SpeechCaptureChunkDispatcher _chunkDispatcher;
    private readonly ActiveSegmentCoordinator _activeSegmentCoordinator;
    private readonly ContinuousSegmentCaptureLifetime _captureLifetime;

    // Auch nach dem Abbau können bereits zugelassene Aufrufe die Sperre noch freigeben müssen.
    private readonly SemaphoreSlim _gate = new(1, 1);
    private SpeechCaptureLocalSessionLease? _lease;
    private volatile SpeechCaptureMode _mode;
    private bool _disposed;

    internal ContinuousSegmentListeningSession(
        SpeechCaptureLocalSessionLifecycle localSessionLifecycle,
        SpeechCaptureChunkDispatcher chunkDispatcher,
        ActiveSegmentCoordinator activeSegmentCoordinator,
        ContinuousSegmentCaptureLifetime captureLifetime)
    {
        _localSessionLifecycle = localSessionLifecycle;
        _chunkDispatcher = chunkDispatcher;
        _activeSegmentCoordinator = activeSegmentCoordinator;
        _captureLifetime = captureLifetime;
    }

    // Aufnahmen lesen den Hörmodus nach Verlassen der Sperre.
    internal SpeechCaptureMode Mode => _mode;

    internal async Task BeginAsync(SpeechCaptureMode mode, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            _captureLifetime.ThrowIfDisposed();

            if (_lease is not null)
            {
                return;
            }

            SpeechCaptureLocalSessionLease? lease = null;
            try
            {
                _activeSegmentCoordinator.ResetToLiveEdge();
                lease = await _localSessionLifecycle.AcquireAsync(cancellationToken).ConfigureAwait(false);
                _chunkDispatcher.RegisterAdditionalConsumer(_activeSegmentCoordinator);
                _mode = mode;
                _lease = lease;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                if (lease is not null)
                {
                    await lease.DisposeAsync().ConfigureAwait(false);
                }

                throw new ContinuousSegmentStreamUnavailableException(
                    "The local continuous segment stream could not start the hot microphone session.",
                    ex);
            }
        }
        finally
        {
            _gate.Release();
        }
    }

    internal async Task<(SpeechAudioMimeType MimeType, long AttemptId)> PrepareCaptureAttemptAsync(
        CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            _captureLifetime.ThrowIfDisposed();

            var listeningLease = _lease;
            if (listeningLease is null)
            {
                throw new InvalidOperationException(
                    "ContinuousSegmentStreamSource.CaptureNextSegmentAsync requires BeginListeningAsync to succeed first.");
            }

            if (listeningLease.RecordingCompletion.IsCompleted)
            {
                SpeechCaptureLocalSessionLease replacement;
                try
                {
                    _activeSegmentCoordinator.ResetToLiveEdge();
                    replacement = await _localSessionLifecycle.AcquireAsync(cancellationToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    throw new ContinuousSegmentStreamUnavailableException(
                        "The local continuous segment stream could not reacquire its ended microphone session.",
                        ex);
                }

                _lease = replacement;
                await listeningLease.DisposeAsync().ConfigureAwait(false);
                listeningLease = replacement;
            }

            var attemptId = _activeSegmentCoordinator.BeginCaptureAttempt();
            if (listeningLease.RecordingCompletion.IsCompleted)
            {
                _activeSegmentCoordinator.FailActiveCapture(new SpeechCaptureSessionEndedException());
            }

            return (listeningLease.MimeType, attemptId);
        }
        finally
        {
            _gate.Release();
        }
    }

    internal async ValueTask StopAsync(CancellationToken cancellationToken)
    {
        if (Volatile.Read(ref _disposed))
        {
            return;
        }

        SpeechCaptureLocalSessionLease? lease;
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            lease = DetachLeaseUnderGate();
        }
        finally
        {
            _gate.Release();
        }

        if (lease is not null)
        {
            _activeSegmentCoordinator.CancelActiveCapture(CaptureCancellationKind.Abort, cancellationToken);
            await lease.DisposeAsync().ConfigureAwait(false);
        }
    }

    internal async Task<(bool Started, SpeechCaptureLocalSessionLease? Lease)> DetachForShutdownAsync()
    {
        await _gate.WaitAsync(CancellationToken.None).ConfigureAwait(false);
        try
        {
            if (_disposed)
            {
                return (false, null);
            }

            Volatile.Write(ref _disposed, true);
            return (true, DetachLeaseUnderGate());
        }
        finally
        {
            _gate.Release();
        }
    }

    private SpeechCaptureLocalSessionLease? DetachLeaseUnderGate()
    {
        var lease = _lease;
        if (lease is not null)
        {
            _chunkDispatcher.UnregisterAdditionalConsumer(_activeSegmentCoordinator);
            _lease = null;
            _activeSegmentCoordinator.ResetToLiveEdge();
        }

        return lease;
    }
}
