using Bunit;
using Microsoft.JSInterop;

namespace Sprechen.Speech.Runtime.Tests.Services;

[Collection(nameof(MicrophoneRecorderTestCollection))]
public sealed class MicrophoneRecorderGateTests : TestContext
{
    [Fact]
    public async Task RequestAccessAsync_WhenHardOffArrivesDuringAcquisition_GatesBeforePublishingTheSession()
    {
        var jsRuntime = new ControlledMicrophoneLifecycleJsRuntime();
        var recorder = MicrophoneTestRecorder.Create(jsRuntime);

        var access = recorder.RequestAccessAsync(CancellationToken.None);
        await jsRuntime.WaitForAcquisitionAsync();
        await recorder.SetMicGateAsync(false, CancellationToken.None);
        jsRuntime.CompleteAcquisition("11");

        await access;

        Assert.Equal([("11", false)], jsRuntime.MicGateCalls);
    }

    [Fact]
    public async Task SetMicGateAsync_WhenDeadSessionReacquisitionWaitsForTheWriter_DoesNotDeadlockRelease()
    {
        var jsRuntime = new GateReleaseReacquisitionJsRuntime();
        var recorder = MicrophoneTestRecorder.Create(jsRuntime);
        await recorder.RequestAccessAsync(CancellationToken.None);

        var start = recorder.StartAsync(CancellationToken.None);
        await jsRuntime.WaitForOldSessionReleaseAsync();
        var gate = recorder.SetMicGateAsync(false, CancellationToken.None);
        await jsRuntime.WaitForGateWriteAsync();

        jsRuntime.FailGateWrite();
        await WaitForLifecycleVersionAsync(recorder, expectedMinimum: 1);
        jsRuntime.CompleteOldSessionRelease();
        await jsRuntime.WaitForSecondAcquisitionAsync();

        await Assert.ThrowsAsync<JSException>(() => gate.WaitAsync(TimeSpan.FromSeconds(5)));
        var startFailure = await Assert.ThrowsAsync<MicrophoneAcquisitionException>(
            () => start.WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.Equal(MicrophoneAcquisitionFailureCode.Unavailable, startFailure.Code);
        Assert.IsType<JSException>(startFailure.InnerException);

        Assert.Equal(2, jsRuntime.AcquireCallCount);
        Assert.Equal(["1", "2"], jsRuntime.ReleasedSessionIds);
    }

    [Fact]
    public async Task SetMicGateAsync_WhenTheTrackWriteFails_ReleasesTheUnhealthySession()
    {
        var acquisition = JSInterop.ArrangeAcquiredSession();
        var gate = JSInterop.SetupVoid("micRecorder.setMicGate", _ => true);
        gate.SetException(new JSException("gate failed"));
        JSInterop.SetupVoid("micRecorder.release", _ => true).SetVoidResult();
        var recorder = MicrophoneTestRecorder.Create(JSInterop.JSRuntime);
        await recorder.RequestAccessAsync(CancellationToken.None);

        await Assert.ThrowsAsync<JSException>(() => recorder.SetMicGateAsync(false, CancellationToken.None));
        gate.SetVoidResult();
        acquisition.SetResult(new MicrophoneAcquisitionDto { SessionId = "2" });
        await recorder.RequestAccessAsync(CancellationToken.None);

        JSInterop.VerifyInvoke("micRecorder.release", calledTimes: 1);
        JSInterop.VerifyInvoke("micRecorder.acquire", calledTimes: 2);
    }

    [Fact]
    public async Task SetMicGateAsync_WhenGateAndReleaseFail_RetriesCleanupBeforeTheNextAcquisition()
    {
        var acquisition = JSInterop.ArrangeAcquiredSession();
        var gate = JSInterop.SetupVoid("micRecorder.setMicGate", _ => true);
        gate.SetException(new JSException("gate failed"));
        var release = JSInterop.SetupVoid("micRecorder.release", _ => true);
        release.SetException(new JSException("release failed"));
        var recorder = MicrophoneTestRecorder.Create(JSInterop.JSRuntime);
        await recorder.RequestAccessAsync(CancellationToken.None);

        var failure = await Assert.ThrowsAsync<AggregateException>(
            () => recorder.SetMicGateAsync(true, CancellationToken.None));
        Assert.Collection(
            failure.InnerExceptions,
            gate => Assert.Equal("gate failed", gate.Message),
            cleanup => Assert.Equal("release failed", cleanup.Message));
        gate.SetVoidResult();
        release.SetVoidResult();
        acquisition.SetResult(new MicrophoneAcquisitionDto { SessionId = "2" });
        await recorder.RequestAccessAsync(CancellationToken.None);

        JSInterop.VerifyInvoke("micRecorder.release", calledTimes: 2);
        JSInterop.VerifyInvoke("micRecorder.acquire", calledTimes: 2);
    }

    [Fact]
    public async Task SetMicGateAsync_WhenAnOldFailureArrivesAfterReacquisition_PreservesTheNewSession()
    {
        var jsRuntime = new DelayedGateJsRuntime(firstGateFails: true);
        var recorder = MicrophoneTestRecorder.Create(jsRuntime);
        var (staleGateWrite, reacquisition, latestGateWrite) = await ReacquireDuringGateWriteAsync(recorder, jsRuntime);
        Assert.Equal(1, jsRuntime.GateCallCount);

        jsRuntime.CompleteFirstGateWrite();
        await staleGateWrite;
        await Task.WhenAll(reacquisition, latestGateWrite);
        await recorder.RequestAccessAsync(CancellationToken.None);
        await recorder.ReleaseAsync(CancellationToken.None);

        Assert.Equal(2, jsRuntime.AcquireCallCount);
        Assert.Equal(["1", "2"], jsRuntime.ReleasedSessionIds);
        Assert.Equal([("1", false), ("2", true)], jsRuntime.MicGateCalls);
    }

    [Fact]
    public async Task SetMicGateAsync_SerializesWritesAndAppliesTheLatestStateAcrossReacquisition()
    {
        var jsRuntime = new DelayedGateJsRuntime(firstGateFails: false);
        var recorder = MicrophoneTestRecorder.Create(jsRuntime);
        var (staleGateWrite, reacquisition, latestGateWrite) = await ReacquireDuringGateWriteAsync(recorder, jsRuntime);
        Assert.Equal(1, jsRuntime.GateCallCount);

        jsRuntime.CompleteFirstGateWrite();
        await Task.WhenAll(staleGateWrite, reacquisition, latestGateWrite);

        Assert.Equal(2, jsRuntime.AcquireCallCount);
        Assert.Equal(["1"], jsRuntime.ReleasedSessionIds);
        Assert.Equal([("1", false), ("2", true)], jsRuntime.MicGateCalls);
    }

    private static async Task<(Task StaleGateWrite, Task Reacquisition, Task LatestGateWrite)>
        ReacquireDuringGateWriteAsync(MicrophoneRecorder recorder, DelayedGateJsRuntime jsRuntime)
    {
        await recorder.RequestAccessAsync(CancellationToken.None);
        var staleGateWrite = recorder.SetMicGateAsync(false, CancellationToken.None);
        await jsRuntime.WaitForFirstGateWriteAsync();
        await recorder.ReleaseAsync(CancellationToken.None);
        var reacquisition = recorder.RequestAccessAsync(CancellationToken.None);
        var latestGateWrite = recorder.SetMicGateAsync(true, CancellationToken.None);
        return (staleGateWrite, reacquisition, latestGateWrite);
    }

    private static async Task WaitForLifecycleVersionAsync(
        MicrophoneRecorder recorder,
        int expectedMinimum)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        while (recorder.SourceOwnershipGeneration < expectedMinimum)
        {
            await Task.Delay(1, timeout.Token);
        }
    }
}
