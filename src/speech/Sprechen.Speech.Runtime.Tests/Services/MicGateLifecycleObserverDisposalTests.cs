using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Sprechen.Speech.Runtime.Tests.Services;

[Collection(nameof(MicGateLifecycleObserverTestCollection))]
public sealed class MicGateLifecycleObserverDisposalTests
{
    [Fact]
    public void Dispose_UnsubscribesBothSourcesOnce_AndRecreatedObserverUsesTheSameSources()
    {
        var tts = new Mock<ITextToSpeechPlaybackState>();
        var earcon = new Mock<IEarconPlaybackState>();
        var bridge = new RecordingMicGateBrowserBridge();

        var observer = Create();
        observer.Dispose();
        observer.Dispose();

        tts.VerifyAdd(state => state.PlaybackStateChanged += It.IsAny<Action>(), Times.Once());
        earcon.VerifyAdd(state => state.PlaybackStateChanged += It.IsAny<Action>(), Times.Once());
        tts.VerifyRemove(state => state.PlaybackStateChanged -= It.IsAny<Action>(), Times.Once());
        earcon.VerifyRemove(state => state.PlaybackStateChanged -= It.IsAny<Action>(), Times.Once());

        using var recreated = Create();
        earcon.Raise(state => state.PlaybackStateChanged += null);
        Assert.Empty(bridge.Snapshot());

        earcon.SetupGet(state => state.IsPlaying).Returns(true);
        earcon.Raise(state => state.PlaybackStateChanged += null);
        Assert.True(recreated.IsHardOff);
        Assert.False(observer.IsHardOff);

        earcon.SetupGet(state => state.IsPlaying).Returns(false);
        earcon.Raise(state => state.PlaybackStateChanged += null);
        Assert.False(recreated.IsHardOff);
        Assert.Equal([false, true], bridge.Snapshot());

        MicGateLifecycleObserver Create() => new(
            tts.Object,
            earcon.Object,
            new StubMicGatePolicyResolver(MicGatePolicy.HardOff),
            bridge,
            NullLogger<MicGateLifecycleObserver>.Instance);
    }

    [Fact]
    public async Task Dispose_CancelsTheRealRecorderCloseAndRestoresTheOpenGate()
    {
        var tts = new RecordingPlaybackState();
        var jsRuntime = new CancellationAwareMicGateJsRuntime();
        var recorder = MicrophoneTestRecorder.Create(jsRuntime);
        await recorder.RequestAccessAsync(CancellationToken.None);
        var observer = CreateObserver(tts, recorder);

        tts.NotifyPlaybackStarted();
        await jsRuntime.WaitForCloseAsync();
        observer.Dispose();
        await jsRuntime.WaitForOpenAsync();
        tts.NotifyPlaybackCompleted();

        Assert.Equal([false, true], jsRuntime.GateWrites);
    }

    [Fact]
    public async Task Dispose_AfterCloseWithoutASession_RestoresOpenBeforeLaterAcquisition()
    {
        var tts = new RecordingPlaybackState();
        var jsRuntime = new CancellationAwareMicGateJsRuntime();
        var recorder = MicrophoneTestRecorder.Create(jsRuntime);
        var observer = CreateObserver(tts, recorder);

        tts.NotifyPlaybackStarted();
        observer.Dispose();
        await recorder.RequestAccessAsync(CancellationToken.None);
        await jsRuntime.WaitForOpenAsync();

        Assert.Equal([true], jsRuntime.GateWrites);
    }

    [Fact]
    public async Task Dispose_FaultsExistingWaitersAndRejectsNewWaits()
    {
        var tts = new RecordingPlaybackState();
        var bridge = new ControlledMicGateBrowserBridge();
        var observer = CreateObserver(tts, bridge);

        tts.NotifyPlaybackStarted();
        await bridge.WaitForCallsAsync(1);
        var pending = observer.WaitUntilOpenAsync(CancellationToken.None).AsTask();

        observer.Dispose();

        await Assert.ThrowsAsync<ObjectDisposedException>(
            () => pending.WaitAsync(TimeSpan.FromSeconds(5)));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => bridge.WaitForCallCompletionAsync(0).WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.Throws<ObjectDisposedException>(
            () => observer.WaitUntilOpenAsync(CancellationToken.None));
    }

    private static MicGateLifecycleObserver CreateObserver(RecordingPlaybackState tts, IMicGateBrowserBridge bridge)
    {
        return new MicGateLifecycleObserver(
            tts,
            new RecordingEarconPlaybackState(),
            new StubMicGatePolicyResolver(MicGatePolicy.HardOff),
            bridge,
            NullLogger<MicGateLifecycleObserver>.Instance);
    }
}
