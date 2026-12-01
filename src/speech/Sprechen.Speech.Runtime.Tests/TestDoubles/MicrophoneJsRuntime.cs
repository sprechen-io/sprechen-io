namespace Sprechen.Speech.Runtime.Tests.TestDoubles;

internal abstract class MicrophoneJsRuntime : ForwardingJsRuntime
{
    protected const string PcmMimeType = "audio/pcm;rate=16000";

    public sealed override ValueTask<TValue> InvokeAsync<TValue>(
        string identifier,
        CancellationToken cancellationToken,
        object?[]? args)
        => identifier switch
        {
            "micRecorder.acquire" => Acquire<TValue>(cancellationToken),
            "micRecorder.setMicGate" => SetMicGate<TValue>(args, cancellationToken),
            "micRecorder.isLive" => IsLive<TValue>(),
            "micRecorder.release" => Release<TValue>(args),
            "micRecorder.connect" => Connect<TValue>(args),
            "micRecorder.disconnect" => Disconnect<TValue>(),
            _ => throw UnexpectedInvocation(identifier)
        };

    protected abstract ValueTask<TValue> Acquire<TValue>(CancellationToken cancellationToken);

    protected abstract ValueTask<TValue> SetMicGate<TValue>(object?[]? args, CancellationToken cancellationToken);

    protected virtual ValueTask<TValue> IsLive<TValue>()
        => throw UnexpectedInvocation("micRecorder.isLive");

    protected virtual ValueTask<TValue> Release<TValue>(object?[]? args)
        => throw UnexpectedInvocation("micRecorder.release");

    protected virtual ValueTask<TValue> Connect<TValue>(object?[]? args)
        => throw UnexpectedInvocation("micRecorder.connect");

    protected virtual ValueTask<TValue> Disconnect<TValue>()
        => throw UnexpectedInvocation("micRecorder.disconnect");

    protected static ValueTask<TValue> AcquiredSession<TValue>(string sessionId)
        => ValueTask.FromResult((TValue)(object)new MicrophoneAcquisitionDto { SessionId = sessionId });

    protected static ValueTask<TValue> AcquireNextSession<TValue>(
        ref int acquisitionCount, TaskCompletionSource? secondAcquisition = null)
    {
        var sessionId = Interlocked.Increment(ref acquisitionCount).ToString();
        if (sessionId == "2")
        {
            secondAcquisition?.TrySetResult();
        }

        return AcquiredSession<TValue>(sessionId);
    }

    private static InvalidOperationException UnexpectedInvocation(string identifier)
        => new($"Unexpected JS invocation '{identifier}'.");
}
