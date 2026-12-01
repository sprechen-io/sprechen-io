namespace Sprechen.Service.Deepgram.Tests.Services;

internal sealed class PendingWebSocketConnect(bool throwCancellation)
{
    private readonly TaskCompletionSource<CancellationToken> _started = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource<bool> _pending = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public Task<CancellationToken> Started => _started.Task;
    public Task<bool> Completion => _pending.Task;

    public void CompleteOnCancellation(CancellationTokenSource source)
    {
        var token = source.Token;
        token.Register(() =>
        {
            if (throwCancellation)
                _pending.TrySetCanceled(token);
            else
                _pending.TrySetResult(false);
        });
        _started.TrySetResult(token);
    }

    public void CancelPending() => _pending.TrySetCanceled();
}
