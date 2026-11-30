using Microsoft.JSInterop;

namespace Sprechen.Speech.Runtime.Tests.TestDoubles;

internal abstract class DelayedGateMicrophoneJsRuntime(bool firstGateFails) : MicrophoneJsRuntime
{
    private readonly TaskCompletionSource _firstGateEntered =
        new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _completeFirstGate =
        new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly MicrophoneCallHistory<string> _releasedSessionIds = new();
    private readonly MicrophoneCallHistory<(string SessionId, bool Enabled)> _micGateCalls = new();
    private int _gateCallCount;

    public int GateCallCount => Volatile.Read(ref _gateCallCount);

    public string[] ReleasedSessionIds => _releasedSessionIds.Snapshot();

    public (string SessionId, bool Enabled)[] MicGateCalls => _micGateCalls.Snapshot();

    public Task WaitForFirstGateWriteAsync()
        => _firstGateEntered.Task.WaitAsync(TimeSpan.FromSeconds(5));

    public void CompleteFirstGateWrite() => _completeFirstGate.TrySetResult();

    protected sealed override ValueTask<TValue> SetMicGate<TValue>(
        object?[]? args, CancellationToken cancellationToken)
        => SetMicGateAsync<TValue>((string)args![0]!, (bool)args[1]!);

    protected sealed override ValueTask<TValue> Release<TValue>(object?[]? args)
    {
        _releasedSessionIds.Add((string)args![0]!);
        return ValueTask.FromResult(default(TValue)!);
    }

    private async ValueTask<TValue> SetMicGateAsync<TValue>(string sessionId, bool enabled)
    {
        _micGateCalls.Add((sessionId, enabled));
        if (Interlocked.Increment(ref _gateCallCount) == 1)
        {
            _firstGateEntered.TrySetResult();
            await _completeFirstGate.Task.ConfigureAwait(false);
            if (firstGateFails)
            {
                throw new JSException("stale gate failure");
            }
        }

        return default!;
    }
}
