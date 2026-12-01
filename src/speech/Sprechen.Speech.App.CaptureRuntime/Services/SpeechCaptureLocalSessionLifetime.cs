namespace Sprechen.Speech.App.CaptureRuntime.Services;

/// <summary>
/// Verwaltet die Zulassung lokaler Mikrofonoperationen und den gemeinsamen Abschluss
/// von Stop und Shutdown. Die Aufrufer führen die eigentlichen Mikrofonübergänge aus.
/// </summary>
internal sealed class SpeechCaptureLocalSessionLifetime
{
    private readonly object _sync = new();
    private readonly CancellationTokenSource _shutdown = new();
    private readonly TimeSpan _shutdownTimeout;
    private CancellationTokenSource _admittedOperations = new();
    private TaskCompletionSource? _stopCompletion;
    private Task? _shutdownTask;
    private bool _disposed;

    internal SpeechCaptureLocalSessionLifetime(TimeSpan shutdownTimeout)
    {
        _shutdownTimeout = CaptureShutdownFence.ResolveTimeout(shutdownTimeout);
    }

    internal bool IsDisposed => _disposed;

    internal bool IsShuttingDown => _shutdown.IsCancellationRequested;

    internal CancellationTokenSource LinkAdmittedOperation(CancellationToken cancellationToken)
    {
        CancellationToken stopToken;
        lock (_sync)
        {
            stopToken = _admittedOperations.Token;
        }

        return CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, _shutdown.Token, stopToken);
    }

    internal (CancellationTokenSource Canceled, CancellationTokenSource Closed) CloseAdmittedOperations()
    {
        var closedOperations = new CancellationTokenSource();
        closedOperations.Cancel();
        CancellationTokenSource canceledOperations;
        // Abbruchcallbacks können neue Operationen anfordern. Zuerst die Zulassung schließen.
        lock (_sync)
        {
            canceledOperations = _admittedOperations;
            _admittedOperations = closedOperations;
        }

        canceledOperations.Cancel();
        return (canceledOperations, closedOperations);
    }

    internal void ReopenAdmittedOperations(CancellationTokenSource closedOperations)
    {
        CancellationTokenSource? replacedOperations = null;
        lock (_sync)
        {
            if (ReferenceEquals(_admittedOperations, closedOperations))
            {
                var reopenedOperations = new CancellationTokenSource();
                if (_shutdown.IsCancellationRequested)
                {
                    reopenedOperations.Cancel();
                }

                _admittedOperations = reopenedOperations;
                replacedOperations = closedOperations;
            }
        }

        replacedOperations?.Dispose();
    }

    internal Task StopAsync(Func<Task> stopAsync, CancellationToken cancellationToken)
    {
        TaskCompletionSource? createdCompletion = null;
        Task completionTask;
        lock (_sync)
        {
            if (_disposed)
            {
                return Task.CompletedTask;
            }

            if (_stopCompletion is null)
            {
                _stopCompletion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                createdCompletion = _stopCompletion;
            }

            completionTask = _stopCompletion.Task;
        }

        if (createdCompletion is not null)
        {
            _ = CompleteStopAsync(stopAsync, createdCompletion);
        }

        return WaitForTerminalOperationAsync(completionTask, cancellationToken);
    }

    private async Task CompleteStopAsync(Func<Task> stopAsync, TaskCompletionSource completion)
    {
        Exception? failure = null;
        try
        {
            await stopAsync().ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            failure = exception;
        }

        lock (_sync)
        {
            if (ReferenceEquals(_stopCompletion, completion)
                && (failure is not null || !_shutdown.IsCancellationRequested))
            {
                _stopCompletion = null;
            }

            if (failure is null)
            {
                completion.TrySetResult();
            }
            else
            {
                completion.TrySetException(failure);
            }
        }
    }

    internal Task ShutdownAsync(
        Func<Task> stopAsync,
        Func<CancellationToken, Task> releaseMicrophoneAsync,
        Action disposeIdleStop)
    {
        lock (_sync)
        {
            if (_disposed)
            {
                return Task.CompletedTask;
            }

            if (_shutdownTask is null)
            {
                var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                var shutdownTask = completion.Task;
                _shutdownTask = shutdownTask;
                _ = CompleteShutdownAsync(stopAsync, releaseMicrophoneAsync, disposeIdleStop, completion);
                return shutdownTask;
            }

            return _shutdownTask;
        }
    }

    private async Task CompleteShutdownAsync(
        Func<Task> stopAsync,
        Func<CancellationToken, Task> releaseMicrophoneAsync,
        Action disposeIdleStop,
        TaskCompletionSource completion)
    {
        try
        {
            await ShutdownCoreAsync(stopAsync, releaseMicrophoneAsync, disposeIdleStop).ConfigureAwait(false);
            completion.TrySetResult();
        }
        catch (Exception exception)
        {
            lock (_sync)
            {
                if (ReferenceEquals(_shutdownTask, completion.Task))
                {
                    _shutdownTask = null;
                }
            }

            completion.TrySetException(exception);
        }
    }

    private async Task ShutdownCoreAsync(
        Func<Task> stopAsync,
        Func<CancellationToken, Task> releaseMicrophoneAsync,
        Action disposeIdleStop)
    {
        // Den Abbruch vor dem ersten await signalisieren. Dadurch wird auch ein
        // laufender Mikrofonerwerb benachrichtigt, wenn DI den Capture-Client
        // vor dieser Lebenszyklusverwaltung entsorgt.
        _shutdown.Cancel();

        using var timeoutCts = new CancellationTokenSource(_shutdownTimeout);
        try
        {
            await StopAsync(stopAsync, timeoutCts.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException exception) when (timeoutCts.IsCancellationRequested)
        {
            throw new TimeoutException("Microphone lifecycle disposal timed out while cleanup continues.", exception);
        }
        catch (TimeoutException)
        {
            throw;
        }
        catch (Exception stopFailure)
        {
            if (timeoutCts.IsCancellationRequested)
            {
                throw new TimeoutException(
                    "Microphone lifecycle disposal timed out while cleanup continues.",
                    stopFailure);
            }

            try
            {
                await releaseMicrophoneAsync(timeoutCts.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException releaseFailure) when (timeoutCts.IsCancellationRequested)
            {
                throw new TimeoutException(
                    "Microphone lifecycle disposal timed out while cleanup continues.",
                    new AggregateException(stopFailure, releaseFailure));
            }
            catch (Exception releaseFailure)
            {
                throw new AggregateException(stopFailure, releaseFailure);
            }
        }

        _disposed = true;
        disposeIdleStop();
        _admittedOperations.Dispose();
        _shutdown.Dispose();
    }

    internal static Task WaitForTerminalOperationAsync(Task task, CancellationToken cancellationToken)
        => cancellationToken.CanBeCanceled ? task.WaitAsync(cancellationToken) : task;
}
