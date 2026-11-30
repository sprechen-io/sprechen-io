namespace Sprechen.Speech.Runtime.Tests.TestDoubles;

internal sealed class CancellationAwareMicGateJsRuntime : MicrophoneJsRuntime
{
    private readonly TaskCompletionSource _closeEntered =
        new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _openApplied =
        new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly MicrophoneCallHistory<bool> _gateWrites = new();

    public bool[] GateWrites => _gateWrites.Snapshot();

    public Task WaitForCloseAsync() => _closeEntered.Task.WaitAsync(TimeSpan.FromSeconds(5));

    public Task WaitForOpenAsync() => _openApplied.Task.WaitAsync(TimeSpan.FromSeconds(5));

    protected override ValueTask<TValue> Acquire<TValue>(CancellationToken cancellationToken)
        => AcquiredSession<TValue>("1");

    protected override ValueTask<TValue> SetMicGate<TValue>(object?[]? args, CancellationToken cancellationToken)
        => SetMicGateAsync<TValue>((bool)args![1]!, cancellationToken);

    private async ValueTask<TValue> SetMicGateAsync<TValue>(
        bool enabled,
        CancellationToken cancellationToken)
    {
        _gateWrites.Add(enabled);

        if (!enabled)
        {
            _closeEntered.TrySetResult();
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken).ConfigureAwait(false);
        }

        _openApplied.TrySetResult();
        return default!;
    }
}
