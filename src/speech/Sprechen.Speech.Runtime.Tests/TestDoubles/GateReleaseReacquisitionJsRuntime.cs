using Microsoft.JSInterop;

namespace Sprechen.Speech.Runtime.Tests.TestDoubles;

internal sealed class GateReleaseReacquisitionJsRuntime : MicrophoneJsRuntime
{
    private readonly TaskCompletionSource _oldSessionReleaseEntered =
        new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _completeOldSessionRelease =
        new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _gateWriteEntered =
        new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _failGateWrite =
        new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _secondAcquisitionCompleted =
        new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly MicrophoneCallHistory<string> _releasedSessionIds = new();
    private int _acquireCallCount;
    private int _releaseCallCount;

    public int AcquireCallCount => Volatile.Read(ref _acquireCallCount);

    public string[] ReleasedSessionIds => _releasedSessionIds.Snapshot();

    public Task WaitForOldSessionReleaseAsync()
        => _oldSessionReleaseEntered.Task.WaitAsync(TimeSpan.FromSeconds(5));

    public Task WaitForGateWriteAsync()
        => _gateWriteEntered.Task.WaitAsync(TimeSpan.FromSeconds(5));

    public Task WaitForSecondAcquisitionAsync()
        => _secondAcquisitionCompleted.Task.WaitAsync(TimeSpan.FromSeconds(5));

    public void CompleteOldSessionRelease() => _completeOldSessionRelease.TrySetResult();

    public void FailGateWrite() => _failGateWrite.TrySetResult();

    protected override ValueTask<TValue> Acquire<TValue>(CancellationToken cancellationToken)
        => AcquireNextSession<TValue>(ref _acquireCallCount, _secondAcquisitionCompleted);

    protected override ValueTask<TValue> IsLive<TValue>() => ValueTask.FromResult((TValue)(object)false);

    protected override ValueTask<TValue> Release<TValue>(object?[]? args)
        => ReleaseAsync<TValue>((string)args![0]!);

    protected override ValueTask<TValue> Disconnect<TValue>() => ValueTask.FromResult(default(TValue)!);

    private async ValueTask<TValue> ReleaseAsync<TValue>(string sessionId)
    {
        _releasedSessionIds.Add(sessionId);
        if (Interlocked.Increment(ref _releaseCallCount) == 1)
        {
            _oldSessionReleaseEntered.TrySetResult();
            await _completeOldSessionRelease.Task.ConfigureAwait(false);
        }

        return default!;
    }

    protected override async ValueTask<TValue> SetMicGate<TValue>(object?[]? args, CancellationToken cancellationToken)
    {
        _gateWriteEntered.TrySetResult();
        await _failGateWrite.Task.ConfigureAwait(false);
        throw new JSException("gate failed");
    }
}
