using Microsoft.JSInterop;

namespace Sprechen.Speech.Runtime.Tests.TestDoubles;

internal sealed class ControlledMicrophoneLifecycleJsRuntime : IJSRuntime
{
    private readonly Acquisition _acquisition = new();
    private readonly BrowserRelease _browserRelease = new();
    private int _connectCallCount;
    private int _disconnectCallCount;
    private int _sessionLive = 1;
    private readonly List<(string SessionId, bool Enabled)> _micGateCalls = [];

    public int AcquireCallCount => _acquisition.CallCount;

    public int ConnectCallCount => Volatile.Read(ref _connectCallCount);

    public int DisconnectCallCount => Volatile.Read(ref _disconnectCallCount);

    public int ReleaseCallCount => _browserRelease.CallCount;

    public (string SessionId, bool Enabled)[] MicGateCalls
    {
        get
        {
            lock (_micGateCalls)
            {
                return [.. _micGateCalls];
            }
        }
    }

    public Task WaitForAcquisitionAsync() => _acquisition.WaitForEntryAsync();

    public Task WaitForBrowserReleaseAsync() => _browserRelease.WaitForEntryAsync();

    public void CompleteAcquisition(string sessionId = "7") => _acquisition.Complete(sessionId);

    public void HoldBrowserRelease() => _browserRelease.Hold();

    public void CompleteBrowserRelease() => _browserRelease.Complete();

    public void SetSessionLive(bool isLive) => Volatile.Write(ref _sessionLive, isLive ? 1 : 0);

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
        => InvokeAsync<TValue>(identifier, CancellationToken.None, args);

    public ValueTask<TValue> InvokeAsync<TValue>(
        string identifier,
        CancellationToken cancellationToken,
        object?[]? args)
    {
        return identifier switch
        {
            "micRecorder.acquire" => _acquisition.InvokeAsync<TValue>(cancellationToken),
            "micRecorder.connect" => ConnectAsync<TValue>(),
            "micRecorder.disconnect" => CompleteVoid<TValue>(ref _disconnectCallCount),
            "micRecorder.release" => _browserRelease.InvokeAsync<TValue>(),
            "micRecorder.setMicGate" => SetMicGate<TValue>(args),
            "micRecorder.isLive" => ValueTask.FromResult(
                (TValue)(object)(Volatile.Read(ref _sessionLive) == 1)),
            _ => throw new InvalidOperationException($"Unexpected JS invocation '{identifier}'.")
        };
    }

    private ValueTask<TValue> ConnectAsync<TValue>()
    {
        Interlocked.Increment(ref _connectCallCount);
        return ValueTask.FromResult((TValue)(object)"audio/pcm;rate=16000");
    }

    private ValueTask<TValue> SetMicGate<TValue>(object?[]? args)
    {
        lock (_micGateCalls)
        {
            _micGateCalls.Add(((string)args![0]!, (bool)args[1]!));
        }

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
