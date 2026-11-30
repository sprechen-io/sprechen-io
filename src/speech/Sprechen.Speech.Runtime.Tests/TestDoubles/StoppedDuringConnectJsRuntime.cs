using MicroSharp.Browser;
using Microsoft.JSInterop;

namespace Sprechen.Speech.Runtime.Tests.TestDoubles;

internal sealed class StoppedDuringConnectJsRuntime : MicrophoneJsRuntime
{
    private readonly TaskCompletionSource _connectEntered =
        new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _connectCompletion =
        new(TaskCreationOptions.RunContinuationsAsynchronously);
    private BrowserMicrophoneSession? _session;
    private int _connectCalls;
    private int _disconnectCalls;

    public int DisconnectCalls => Volatile.Read(ref _disconnectCalls);

    public Task WaitForConnectAsync()
        => _connectEntered.Task.WaitAsync(TimeSpan.FromSeconds(5));

    public Task EndBrowserSessionAsync()
        => (_session ?? throw new InvalidOperationException("The browser callback is not connected."))
            .OnCaptureFault("MICROPHONE_TRACK_ENDED");

    public void CompleteConnect() => _connectCompletion.TrySetResult();

    protected override ValueTask<TValue> Acquire<TValue>(CancellationToken cancellationToken)
        => AcquiredSession<TValue>("1");

    protected override ValueTask<TValue> IsLive<TValue>() => ValueTask.FromResult((TValue)(object)true);

    protected override ValueTask<TValue> SetMicGate<TValue>(object?[]? args, CancellationToken cancellationToken)
        => ValueTask.FromResult(default(TValue)!);

    protected override async ValueTask<TValue> Connect<TValue>(object?[]? args)
    {
        var call = Interlocked.Increment(ref _connectCalls);
        _session = Assert.IsType<DotNetObjectReference<BrowserMicrophoneSession>>(args![1]).Value;
        if (call == 1)
        {
            _connectEntered.TrySetResult();
            await _connectCompletion.Task.ConfigureAwait(false);
        }

        return (TValue)(object)PcmMimeType;
    }

    protected override ValueTask<TValue> Disconnect<TValue>()
    {
        if (Interlocked.Increment(ref _disconnectCalls) == 1)
        {
            throw new JSException("disconnect failed");
        }

        return ValueTask.FromResult(default(TValue)!);
    }
}
