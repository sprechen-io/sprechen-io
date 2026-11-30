using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Sprechen.Speech.Runtime.Tests.Services;

[Collection(nameof(MicGateLifecycleObserverTestCollection))]
public sealed class MicGateLifecycleObserverBridgeTests
{
    private readonly RecordingPlaybackState _tts = new();
    private readonly ControlledMicGateBrowserBridge _bridge = new();

    [Fact]
    public async Task RapidCloseThenOpen_PublishesTheLatestDesiredStateWithoutWaitingForThePriorCall()
    {
        using var observer = CreateObserver();

        _tts.NotifyPlaybackStarted();
        await _bridge.WaitForCallsAsync(1);
        var wait = observer.WaitUntilOpenAsync(CancellationToken.None).AsTask();

        _tts.NotifyPlaybackCompleted();
        await _bridge.WaitForCallsAsync(2);
        Assert.Equal([false, true], _bridge.Snapshot());
        Assert.False(wait.IsCompleted);

        _bridge.CompleteCall(0);
        Assert.False(wait.IsCompleted);

        _bridge.CompleteCall(1);
        await wait.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.False(observer.IsHardOff);
    }

    [Fact]
    public async Task FailedClose_FaultsCapturesWaitingBeforeArmingUntilPlaybackEnds()
    {
        using var observer = CreateObserver();

        _tts.NotifyPlaybackStarted();
        await _bridge.WaitForCallsAsync(1);
        var existingWaiter = observer.WaitUntilOpenAsync(CancellationToken.None).AsTask();
        var gateFailure = new InvalidOperationException("gate close failed and released the session");

        _bridge.FailCall(0, gateFailure);

        var existingFailure = await Assert.ThrowsAsync<InvalidOperationException>(() => existingWaiter);
        var laterFailure = await Assert.ThrowsAsync<InvalidOperationException>(
            () => observer.WaitUntilOpenAsync(CancellationToken.None).AsTask());
        Assert.Same(gateFailure, existingFailure);
        Assert.Same(gateFailure, laterFailure);

        _tts.NotifyPlaybackCompleted();
        await _bridge.WaitForCallsAsync(2);
        _bridge.CompleteCall(1);
        Assert.True(SpinWait.SpinUntil(() => !observer.IsHardOff, TimeSpan.FromSeconds(2)));
        await observer.WaitUntilOpenAsync(CancellationToken.None);

        Assert.False(observer.IsHardOff);
    }

    [Fact]
    public async Task FailedBridgeCall_IsLoggedAtWarning_NotOnlyDeliveredToWaiters()
    {
        var logger = new CapturingMicGateLogger();
        using var observer = CreateObserver(logger);

        _tts.NotifyPlaybackStarted();
        await _bridge.WaitForCallsAsync(1);
        var waiter = observer.WaitUntilOpenAsync(CancellationToken.None).AsTask();
        var gateFailure = new InvalidOperationException("gate close failed");
        _bridge.FailCall(0, gateFailure);
        Assert.Same(gateFailure, await Assert.ThrowsAsync<InvalidOperationException>(() => waiter));

        var warning = Assert.Single(logger.Entries, entry => entry.Level == LogLevel.Warning);
        Assert.Same(gateFailure, warning.Exception);
        Assert.Contains("MicGate browser bridge call failed", warning.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task StartEndStartEnd_ReleasesWaitersOnlyForTheLatestDesiredStateConfirmation()
    {
        using var observer = CreateObserver();

        _tts.NotifyPlaybackStarted();
        await _bridge.WaitForCallsAsync(1);
        var wait = observer.WaitUntilOpenAsync(CancellationToken.None).AsTask();
        _tts.NotifyPlaybackCompleted();
        await _bridge.WaitForCallsAsync(2);

        _tts.NotifyPlaybackStarted();
        await _bridge.WaitForCallsAsync(3);
        Assert.Equal([false, true, false], _bridge.Snapshot());
        Assert.False(wait.IsCompleted);

        _tts.NotifyPlaybackCompleted();
        await _bridge.WaitForCallsAsync(4);
        Assert.Equal([false, true, false, true], _bridge.Snapshot());
        Assert.False(wait.IsCompleted);

        _bridge.CompleteCall(1);
        _bridge.CompleteCall(2);
        _bridge.CompleteCall(0);
        Assert.False(wait.IsCompleted);

        _bridge.CompleteCall(3);
        await wait.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.False(observer.IsHardOff);
    }

    private MicGateLifecycleObserver CreateObserver(ILogger<MicGateLifecycleObserver>? logger = null)
    {
        return new MicGateLifecycleObserver(
            _tts,
            new RecordingEarconPlaybackState(),
            new StubMicGatePolicyResolver(MicGatePolicy.HardOff),
            _bridge,
            logger ?? NullLogger<MicGateLifecycleObserver>.Instance);
    }
}

[CollectionDefinition(nameof(MicGateLifecycleObserverTestCollection))]
public sealed class MicGateLifecycleObserverTestCollection
{
}
