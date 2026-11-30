namespace Sprechen.Speech.App.CaptureRuntime.Services;

/// <summary>
/// Verfolgt zugelassene Segmentaufnahmen bis zum Abschluss und begrenzt die Wartezeiten beim Abbau.
/// </summary>
internal sealed class ContinuousSegmentCaptureLifetime(TimeSpan shutdownTimeout)
{
    private readonly TimeSpan _shutdownTimeout = CaptureShutdownFence.ResolveTimeout(shutdownTimeout);
    // Zugelassene Aufrufe dürfen auch nach Ablauf der Wartezeit noch mit dem Token arbeiten.
    private readonly CancellationTokenSource _shutdown = new();
    private readonly object _captureSync = new();
    private readonly HashSet<Task> _captureFences = [];
    private readonly object _disposeSync = new();
    private Task? _disposeTask;

    internal bool IsShuttingDown => _shutdown.IsCancellationRequested;

    internal CancellationTokenSource LinkCancellation(CancellationToken cancellationToken)
        => CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, _shutdown.Token);

    internal Task<CapturedSpeechAudio> TrackCapture(
        Func<CancellationToken, Task<CapturedSpeechAudio>> captureAsync,
        CancellationToken cancellationToken)
    {
        ThrowIfDisposed();

        var completion = new TaskCompletionSource<CapturedSpeechAudio>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        // Die Aufnahme unter derselben Sperre eintragen, unter der der Abbau die Tasks erfasst.
        lock (_captureSync)
        {
            ThrowIfDisposed();
            _captureFences.Add(completion.Task);
        }

        _ = CompleteCaptureAsync(captureAsync, completion, cancellationToken);
        return completion.Task;
    }

    private async Task CompleteCaptureAsync(
        Func<CancellationToken, Task<CapturedSpeechAudio>> captureAsync,
        TaskCompletionSource<CapturedSpeechAudio> completion,
        CancellationToken cancellationToken)
    {
        using var linkedCts = LinkCancellation(cancellationToken);

        try
        {
            var captured = await captureAsync(linkedCts.Token).ConfigureAwait(false);
            completion.TrySetResult(captured);
        }
        catch (OperationCanceledException) when (IsShuttingDown)
        {
            completion.TrySetException(new ObjectDisposedException(nameof(ContinuousSegmentStreamSource)));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            completion.TrySetCanceled(cancellationToken);
        }
        catch (Exception exception)
        {
            completion.TrySetException(exception);
        }
        finally
        {
            lock (_captureSync)
            {
                _captureFences.Remove(completion.Task);
            }
        }
    }

    internal ValueTask DisposeAsync(Func<Task> cleanupAsync)
    {
        lock (_disposeSync)
        {
            return new ValueTask(_disposeTask ??= DisposeCoreAsync(cleanupAsync));
        }
    }

    private async Task DisposeCoreAsync(Func<Task> cleanupAsync)
    {
        _shutdown.Cancel();
        await cleanupAsync().ConfigureAwait(false);
    }

    internal async Task AwaitLeaseDisposalAsync(Task disposal)
    {
        try
        {
            await disposal.WaitAsync(_shutdownTimeout).ConfigureAwait(false);
        }
        catch (TimeoutException)
        {
            _ = disposal.ContinueWith(
                static completed => _ = completed.Exception,
                CancellationToken.None,
                TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously,
                TaskScheduler.Default);
        }
    }

    internal Task JoinCaptureFencesAsync()
    {
        Task[] captures;
        lock (_captureSync)
        {
            captures = _captureFences.ToArray();
        }

        return CaptureShutdownFence.JoinAsync(captures, _shutdownTimeout);
    }

    internal void ThrowIfDisposed()
    {
        if (IsShuttingDown)
        {
            throw new ObjectDisposedException(nameof(ContinuousSegmentStreamSource));
        }
    }
}
