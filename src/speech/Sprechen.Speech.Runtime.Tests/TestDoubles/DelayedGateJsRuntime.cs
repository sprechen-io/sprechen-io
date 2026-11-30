namespace Sprechen.Speech.Runtime.Tests.TestDoubles;

internal sealed class DelayedGateJsRuntime(bool firstGateFails) : DelayedGateMicrophoneJsRuntime(firstGateFails)
{
    private int _acquireCallCount;

    public int AcquireCallCount => Volatile.Read(ref _acquireCallCount);

    protected override ValueTask<TValue> Acquire<TValue>(CancellationToken cancellationToken)
        => AcquireNextSession<TValue>(ref _acquireCallCount);

    protected override ValueTask<TValue> IsLive<TValue>() => ValueTask.FromResult((TValue)(object)true);
}
