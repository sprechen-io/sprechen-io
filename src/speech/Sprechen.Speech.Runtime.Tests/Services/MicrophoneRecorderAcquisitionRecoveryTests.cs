using Bunit;
using MicroSharp.Browser;
using Microsoft.JSInterop;

namespace Sprechen.Speech.Runtime.Tests.Services;

[Collection(nameof(MicrophoneRecorderTestCollection))]
public sealed class MicrophoneRecorderAcquisitionRecoveryTests : TestContext
{
    [Fact]
    public async Task RequestAccessAsync_WhenBrowserReleaseNeverCompletes_PublishesUnavailableAndRemainsRetryable()
    {
        var jsRuntime = new ControlledMicrophoneLifecycleJsRuntime();
        jsRuntime.CompleteAcquisition();
        jsRuntime.HoldBrowserRelease();
        var recorder = MicrophoneTestRecorder.Create(
            jsRuntime,
            releaseProgressTimeout: TimeSpan.FromMilliseconds(20));
        await recorder.RequestAccessAsync(CancellationToken.None);

        await Assert.ThrowsAsync<TimeoutException>(
            () => recorder.ReleaseAsync(CancellationToken.None));
        var unavailable = await Assert.ThrowsAsync<MicrophoneAcquisitionException>(
            () => recorder.RequestAccessAsync(CancellationToken.None));

        Assert.Equal(MicrophoneAcquisitionFailureCode.Unavailable, unavailable.Code);
        Assert.IsType<TimeoutException>(unavailable.InnerException);
        Assert.Equal(2, jsRuntime.ReleaseCallCount);

        jsRuntime.CompleteBrowserRelease();
        await recorder.RequestAccessAsync(CancellationToken.None);

        Assert.Equal(3, jsRuntime.ReleaseCallCount);
        Assert.Equal(2, jsRuntime.AcquireCallCount);
    }

    [Fact]
    public async Task RequestAccessAsync_WhenPendingAcquisitionNeverCompletes_RemainsTypedAndRetryable()
    {
        var jsRuntime = new ControlledMicrophoneLifecycleJsRuntime();
        var recorder = MicrophoneTestRecorder.Create(
            jsRuntime,
            releaseProgressTimeout: TimeSpan.FromMilliseconds(20));
        using var accessCancellation = new CancellationTokenSource();
        var access = recorder.RequestAccessAsync(accessCancellation.Token);
        await jsRuntime.WaitForAcquisitionAsync();
        accessCancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => access);

        await Assert.ThrowsAsync<TimeoutException>(
            () => recorder.ReleaseAsync(CancellationToken.None));
        var unavailable = await Assert.ThrowsAsync<MicrophoneAcquisitionException>(
            () => recorder.RequestAccessAsync(CancellationToken.None));

        Assert.Equal(MicrophoneAcquisitionFailureCode.Unavailable, unavailable.Code);
        Assert.IsType<TimeoutException>(unavailable.InnerException);
        Assert.Equal(0, jsRuntime.ReleaseCallCount);

        jsRuntime.CompleteAcquisition();
        await recorder.RequestAccessAsync(CancellationToken.None);

        Assert.Equal(1, jsRuntime.ReleaseCallCount);
        Assert.Equal(2, jsRuntime.AcquireCallCount);
    }

    [Fact]
    public async Task ReleaseAsync_WhenPendingAcquisitionCompletesLate_ReleasesWithoutAnotherLifecycleCall()
    {
        var jsRuntime = new ControlledMicrophoneLifecycleJsRuntime();
        var recorder = MicrophoneTestRecorder.Create(
            jsRuntime,
            releaseProgressTimeout: TimeSpan.FromMilliseconds(20));
        using var accessCancellation = new CancellationTokenSource();
        var access = recorder.RequestAccessAsync(accessCancellation.Token);
        await jsRuntime.WaitForAcquisitionAsync();
        accessCancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => access);
        await Assert.ThrowsAsync<TimeoutException>(
            () => recorder.ReleaseAsync(CancellationToken.None));

        jsRuntime.CompleteAcquisition("41");
        await jsRuntime.WaitForBrowserReleaseAsync().WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Equal(1, jsRuntime.ReleaseCallCount);
        Assert.Equal(1, jsRuntime.AcquireCallCount);
    }

    [Fact]
    public async Task ReleaseAsync_DuringPendingAcquisitionRecovery_SerializesBehindTheRecovery()
    {
        var jsRuntime = new ControlledMicrophoneLifecycleJsRuntime();
        var recorder = MicrophoneTestRecorder.Create(
            jsRuntime,
            releaseProgressTimeout: TimeSpan.FromMilliseconds(100));
        using var accessCancellation = new CancellationTokenSource();
        var initialAccess = recorder.RequestAccessAsync(accessCancellation.Token);
        await jsRuntime.WaitForAcquisitionAsync();
        accessCancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => initialAccess);
        await Assert.ThrowsAsync<TimeoutException>(
            () => recorder.ReleaseAsync(CancellationToken.None));

        var recovery = recorder.RequestAccessAsync(CancellationToken.None);
        var release = recorder.ReleaseAsync(CancellationToken.None);
        jsRuntime.CompleteAcquisition();

        await Task.WhenAll(recovery, release);
        await recorder.RequestAccessAsync(CancellationToken.None);

        Assert.Equal(2, jsRuntime.ReleaseCallCount);
        Assert.Equal(3, jsRuntime.AcquireCallCount);
    }

    [Fact]
    public async Task RequestAccessAsync_WhenDeadSessionReleaseStalls_UsesTheQuarantineRetryPath()
    {
        var jsRuntime = new ControlledMicrophoneLifecycleJsRuntime();
        jsRuntime.CompleteAcquisition();
        var recorder = MicrophoneTestRecorder.Create(
            jsRuntime,
            releaseProgressTimeout: TimeSpan.FromMilliseconds(20));
        await recorder.RequestAccessAsync(CancellationToken.None);
        jsRuntime.SetSessionLive(false);
        jsRuntime.HoldBrowserRelease();

        var first = await Assert.ThrowsAsync<MicrophoneAcquisitionException>(
            () => recorder.RequestAccessAsync(CancellationToken.None));
        var second = await Assert.ThrowsAsync<MicrophoneAcquisitionException>(
            () => recorder.RequestAccessAsync(CancellationToken.None));

        Assert.Equal(MicrophoneAcquisitionFailureCode.Unavailable, first.Code);
        Assert.IsType<TimeoutException>(first.InnerException);
        Assert.Equal(MicrophoneAcquisitionFailureCode.Unavailable, second.Code);
        Assert.IsType<TimeoutException>(second.InnerException);
        Assert.Equal(2, jsRuntime.ReleaseCallCount);
        Assert.Equal(1, jsRuntime.AcquireCallCount);

        jsRuntime.CompleteBrowserRelease();
        await recorder.RequestAccessAsync(CancellationToken.None);

        Assert.Equal(3, jsRuntime.ReleaseCallCount);
        Assert.Equal(2, jsRuntime.AcquireCallCount);
    }

    [Fact]
    public async Task StartAsync_WhenRetainedBrowserSessionIsDead_ReleasesAndReacquires()
    {
        var acquisition = JSInterop.ArrangeAcquiredSession();
        JSInterop.Setup<string>("micRecorder.connect", _ => true).SetResult("audio/pcm;rate=16000");
        JSInterop.SetupVoid("micRecorder.disconnect", _ => true).SetVoidResult();
        JSInterop.Setup<bool>("micRecorder.isLive", _ => true).SetResult(false);
        JSInterop.SetupVoid("micRecorder.release", _ => true).SetVoidResult();
        var recorder = MicrophoneTestRecorder.Create(JSInterop.JSRuntime);
        await using var first = await recorder.StartAsync(CancellationToken.None);
        await recorder.StopAsync(CancellationToken.None);
        acquisition.SetResult(new MicrophoneAcquisitionDto { SessionId = "2" });

        await using var second = await recorder.StartAsync(CancellationToken.None);

        Assert.Equal(first.MimeType, second.MimeType);
        JSInterop.VerifyInvoke("micRecorder.isLive", calledTimes: 1);
        JSInterop.VerifyInvoke("micRecorder.release", calledTimes: 1);
        JSInterop.VerifyInvoke("micRecorder.acquire", calledTimes: 2);
    }

    [Fact]
    public async Task BrowserSessionEnded_StopsTheRecordingAndTheNextStartReacquires()
    {
        var acquisition = JSInterop.ArrangeAcquiredSession();
        JSInterop.SetupVoid("micRecorder.disconnect", _ => true).SetVoidResult();
        JSInterop.Setup<bool>("micRecorder.isLive", _ => true).SetResult(false);
        JSInterop.SetupVoid("micRecorder.release", _ => true).SetVoidResult();
        DotNetObjectReference<BrowserMicrophoneSession>? session = null;
        JSInterop.Setup<string>("micRecorder.connect", invocation =>
        {
            session = Assert.IsType<DotNetObjectReference<BrowserMicrophoneSession>>(invocation.Arguments[1]);
            return true;
        }).SetResult("audio/pcm;rate=16000");
        var recorder = MicrophoneTestRecorder.Create(JSInterop.JSRuntime);
        await recorder.StartAsync(CancellationToken.None);

        await session!.Value.OnCaptureFault("MICROPHONE_TRACK_ENDED");
        acquisition.SetResult(new MicrophoneAcquisitionDto { SessionId = "2" });
        await using var second = await recorder.StartAsync(CancellationToken.None);

        JSInterop.VerifyInvoke("micRecorder.disconnect", calledTimes: 1);
        JSInterop.VerifyInvoke("micRecorder.isLive", calledTimes: 1);
        JSInterop.VerifyInvoke("micRecorder.release", calledTimes: 1);
        JSInterop.VerifyInvoke("micRecorder.acquire", calledTimes: 2);
    }
}
