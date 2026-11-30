namespace Sprechen.Speech.Runtime.Tests.TestDoubles;

/// <summary>
/// Hält den ersten Aufruf zum Setzen der Mikrofonfreigabe an und lässt ihn auf
/// Zuruf scheitern. Die Sitzung wird als inaktiv gemeldet, damit ein Test sie
/// vor dem verspäteten Fehler austauschen lassen kann.
/// </summary>
internal sealed class ReplacedSessionGateJsRuntime() : DelayedGateMicrophoneJsRuntime(firstGateFails: true)
{
    private readonly TaskCompletionSource _secondAcquisitionEntered =
        new(TaskCreationOptions.RunContinuationsAsynchronously);
    private int _acquireCallCount;

    public Task WaitForSecondAcquisitionAsync()
        => _secondAcquisitionEntered.Task.WaitAsync(TimeSpan.FromSeconds(5));

    protected override ValueTask<TValue> Acquire<TValue>(CancellationToken cancellationToken)
        => AcquireNextSession<TValue>(ref _acquireCallCount, _secondAcquisitionEntered);

    protected override ValueTask<TValue> IsLive<TValue>() => ValueTask.FromResult((TValue)(object)false);

    protected override ValueTask<TValue> Connect<TValue>(object?[]? args)
        => ValueTask.FromResult((TValue)(object)PcmMimeType);

    protected override ValueTask<TValue> Disconnect<TValue>() => ValueTask.FromResult(default(TValue)!);
}
