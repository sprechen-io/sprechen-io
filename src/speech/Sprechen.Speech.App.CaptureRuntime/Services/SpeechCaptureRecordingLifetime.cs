namespace Sprechen.Speech.App.CaptureRuntime.Services;

/// <summary>
/// Registriert laufende Aufnahmen und wartet beim Freigeben begrenzt auf ihren Abschluss.
/// Der Sitzungsabbau und die Registrierung einer neuen Aufnahme verwenden dieselbe Sperre.
/// </summary>
internal sealed class SpeechCaptureRecordingLifetime
{
    private readonly TimeSpan _shutdownTimeout;
    private readonly object _captureSync = new();
    private readonly HashSet<Task> _captureFences = [];
    private readonly CancellationTokenSource _shutdown = new();
    private Task? _disposeTask;
    private bool _disposed;

    internal SpeechCaptureRecordingLifetime(TimeSpan shutdownTimeout)
    {
        _shutdownTimeout = CaptureShutdownFence.ResolveTimeout(shutdownTimeout);
    }

    internal CancellationToken ShutdownToken => _shutdown.Token;

    internal Task<CapturedSpeechAudio> StartRecord(Func<Task<CapturedSpeechAudio>> record)
    {
        lock (_captureSync)
        {
            ThrowIfDisposed();
            var capture = record();
            _captureFences.Add(capture);
            _ = RemoveCaptureFenceAsync(capture);
            return capture;
        }
    }

    internal ValueTask DisposeAsync(SpeechCaptureLocalSessionLifecycle localSessionLifecycle)
    {
        lock (_captureSync)
        {
            return new ValueTask(_disposeTask ??= DisposeCoreAsync(localSessionLifecycle));
        }
    }

    internal void ThrowIfDisposed()
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(nameof(SpeechCaptureClient));
        }
    }

    private async Task DisposeCoreAsync(SpeechCaptureLocalSessionLifecycle localSessionLifecycle)
    {
        _shutdown.Cancel();

        Task[] captures;
        lock (_captureSync)
        {
            _disposed = true;
            captures = _captureFences.ToArray();
        }

        try
        {
            await localSessionLifecycle.ShutdownAsync().ConfigureAwait(false);
        }
        catch (Exception)
        {
            // Fehler beim Sitzungsabbau dürfen das Warten auf laufende Aufnahmen nicht überspringen.
        }

        await CaptureShutdownFence.JoinAsync(captures, _shutdownTimeout).ConfigureAwait(false);
    }

    private async Task RemoveCaptureFenceAsync(Task<CapturedSpeechAudio> capture)
    {
        try
        {
            await capture.ConfigureAwait(false);
        }
        catch (Exception)
        {
            // Der Aufrufer erhält das Ergebnis über die ursprüngliche Task.
        }
        finally
        {
            lock (_captureSync)
            {
                _captureFences.Remove(capture);
            }
        }
    }
}
