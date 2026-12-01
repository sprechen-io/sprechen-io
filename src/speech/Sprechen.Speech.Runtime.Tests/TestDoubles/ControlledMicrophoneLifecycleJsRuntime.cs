namespace Sprechen.Speech.Runtime.Tests.TestDoubles;

internal sealed class ControlledMicrophoneLifecycleJsRuntime : MicrophoneJsRuntime
{
    private readonly Acquisition _acquisition = new();
    private readonly BrowserRelease _browserRelease = new();
    private int _connectCallCount;
    private int _disconnectCallCount;
    private int _sessionLive = 1;
    private readonly MicrophoneCallHistory<(string SessionId, bool Enabled)> _micGateCalls = new();

    public int AcquireCallCount => _acquisition.CallCount;

    public int ConnectCallCount => Volatile.Read(ref _connectCallCount);

    public int DisconnectCallCount => Volatile.Read(ref _disconnectCallCount);

    public int ReleaseCallCount => _browserRelease.CallCount;

    public (string SessionId, bool Enabled)[] MicGateCalls => _micGateCalls.Snapshot();

    public Task WaitForAcquisitionAsync() => _acquisition.WaitForEntryAsync();

    public Task WaitForBrowserReleaseAsync() => _browserRelease.WaitForEntryAsync();

    public void CompleteAcquisition(string sessionId = "7") => _acquisition.Complete(sessionId);

    public void HoldBrowserRelease() => _browserRelease.Hold();

    public void CompleteBrowserRelease() => _browserRelease.Complete();

    public void SetSessionLive(bool isLive) => Volatile.Write(ref _sessionLive, isLive ? 1 : 0);

    protected override ValueTask<TValue> Acquire<TValue>(CancellationToken cancellationToken)
        => _acquisition.InvokeAsync<TValue>(cancellationToken);

    protected override ValueTask<TValue> Disconnect<TValue>() => CompleteVoid<TValue>(ref _disconnectCallCount);

    protected override ValueTask<TValue> Release<TValue>(object?[]? args)
        => _browserRelease.InvokeAsync<TValue>();

    protected override ValueTask<TValue> IsLive<TValue>()
        => ValueTask.FromResult((TValue)(object)(Volatile.Read(ref _sessionLive) == 1));

    protected override ValueTask<TValue> Connect<TValue>(object?[]? args)
    {
        Interlocked.Increment(ref _connectCallCount);
        return ValueTask.FromResult((TValue)(object)PcmMimeType);
    }

    protected override ValueTask<TValue> SetMicGate<TValue>(object?[]? args, CancellationToken cancellationToken)
    {
        _micGateCalls.Add(((string)args![0]!, (bool)args[1]!));
        return ValueTask.FromResult(default(TValue)!);
    }

    private static ValueTask<TValue> CompleteVoid<TValue>(ref int callCount)
    {
        Interlocked.Increment(ref callCount);
        return ValueTask.FromResult(default(TValue)!);
    }

    private sealed class Acquisition
    {
        private readonly TaskCompletionSource _entered = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource<string> _sessionId = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int _callCount;

        public int CallCount => Volatile.Read(ref _callCount);

        public Task WaitForEntryAsync() => _entered.Task;

        public void Complete(string sessionId) => _sessionId.TrySetResult(sessionId);

        public async ValueTask<TValue> InvokeAsync<TValue>(CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref _callCount);
            _entered.TrySetResult();
            var sessionId = await _sessionId.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
            return (TValue)(object)new MicrophoneAcquisitionDto { SessionId = sessionId };
        }
    }

    private sealed class BrowserRelease
    {
        private readonly TaskCompletionSource _entered = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int _callCount;
        private int _hold;

        public int CallCount => Volatile.Read(ref _callCount);

        public Task WaitForEntryAsync() => _entered.Task;

        public void Hold() => Volatile.Write(ref _hold, 1);

        public void Complete() => _completion.TrySetResult();

        public async ValueTask<TValue> InvokeAsync<TValue>()
        {
            Interlocked.Increment(ref _callCount);
            _entered.TrySetResult();
            if (Volatile.Read(ref _hold) == 1)
            {
                await _completion.Task.ConfigureAwait(false);
            }

            return default!;
        }
    }
}
