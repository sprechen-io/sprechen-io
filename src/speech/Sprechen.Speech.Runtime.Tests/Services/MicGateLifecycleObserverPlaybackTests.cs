using Microsoft.Extensions.Logging.Abstractions;

namespace Sprechen.Speech.Runtime.Tests.Services;

[Collection(nameof(MicGateLifecycleObserverTestCollection))]
public sealed class MicGateLifecycleObserverPlaybackTests
{
    private readonly RecordingPlaybackState _tts = new();
    private readonly RecordingEarconPlaybackState _earcon = new();
    private readonly RecordingMicGateBrowserBridge _bridge = new();

    [Fact]
    public void RisingEdge_WhenPolicyIsHardOff_GatesMicOnce()
    {
        using var observer = CreateObserver();

        _tts.NotifyPlaybackStarted();
        _bridge.WaitForCalls(1, TimeSpan.FromSeconds(2));

        Assert.Equal([false], _bridge.Snapshot());
        Assert.True(observer.IsHardOff);
    }

    [Fact]
    public void RisingEdge_WhenPolicyIsHeuristic_DoesNotInvokeBridge()
    {
        using var observer = CreateObserver(MicGatePolicy.Heuristic);

        _tts.NotifyPlaybackStarted();
        // Unerwarteten asynchronen Aufrufen vor der Prüfung kurz Zeit geben.
        Thread.Sleep(50);

        Assert.Empty(_bridge.Snapshot());
        Assert.False(observer.IsHardOff);
    }

    [Fact]
    public void FallingEdge_AfterHardOff_ReleasesMicOnce()
    {
        using var observer = CreateObserver();

        _tts.NotifyPlaybackStarted();
        _bridge.WaitForCalls(1, TimeSpan.FromSeconds(2));
        _tts.NotifyPlaybackCompleted();
        _bridge.WaitForCalls(2, TimeSpan.FromSeconds(2));

        Assert.Equal([false, true], _bridge.Snapshot());
        Assert.False(observer.IsHardOff);
    }

    [Fact]
    public void OverlappingTtsAndEarcon_DoesNotEmitPrematureRelease()
    {
        // Solange TTS weiterläuft, darf das zwischenzeitliche Ende des Earcons die Sperre nicht lösen.
        using var observer = CreateObserver();

        _tts.NotifyPlaybackStarted();
        _bridge.WaitForCalls(1, TimeSpan.FromSeconds(2));

        Assert.Equal([false], _bridge.Snapshot());
        Assert.True(observer.IsHardOff);

        _earcon.NotifyPlaybackStarted();
        Thread.Sleep(20);

        Assert.Equal([false], _bridge.Snapshot());
        Assert.True(observer.IsHardOff);

        _earcon.NotifyPlaybackCompleted();
        Thread.Sleep(20);

        Assert.Equal([false], _bridge.Snapshot());
        Assert.True(observer.IsHardOff);

        _tts.NotifyPlaybackCompleted();
        _bridge.WaitForCalls(2, TimeSpan.FromSeconds(2));

        Assert.Equal([false, true], _bridge.Snapshot());
        Assert.False(observer.IsHardOff);
    }

    [Fact]
    public void IsHardOff_TracksRisingEdgeSynchronouslyAndFallingEdgeAfterBrowserConfirmation()
    {
        using var observer = CreateObserver();

        Assert.False(observer.IsHardOff);

        _tts.NotifyPlaybackStarted();

        Assert.True(observer.IsHardOff, "IsHardOff must reflect the rising edge synchronously inside the observer's lock.");

        _tts.NotifyPlaybackCompleted();
        _bridge.WaitForCalls(2, TimeSpan.FromSeconds(2));
        Assert.True(SpinWait.SpinUntil(() => !observer.IsHardOff, TimeSpan.FromSeconds(2)));

        Assert.False(observer.IsHardOff);
    }

    private MicGateLifecycleObserver CreateObserver(MicGatePolicy policy = MicGatePolicy.HardOff)
    {
        return new MicGateLifecycleObserver(
            _tts,
            _earcon,
            new StubMicGatePolicyResolver(policy),
            _bridge,
            NullLogger<MicGateLifecycleObserver>.Instance);
    }
}
