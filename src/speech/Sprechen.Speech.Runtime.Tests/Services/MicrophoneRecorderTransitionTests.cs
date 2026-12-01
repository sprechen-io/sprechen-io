using Bunit;
using Microsoft.JSInterop;

namespace Sprechen.Speech.Runtime.Tests.Services;

[Collection(nameof(MicrophoneRecorderTestCollection))]
public sealed class MicrophoneRecorderTransitionTests : TestContext
{
    [Fact]
    public async Task StopAsync_DuringAcquisition_StopsThePendingStartAndKeepsTheSessionReusable()
    {
        var jsRuntime = new ControlledMicrophoneLifecycleJsRuntime();
        var recorder = MicrophoneTestRecorder.Create(jsRuntime);

        var start = recorder.StartAsync(CancellationToken.None);
        await jsRuntime.WaitForAcquisitionAsync();
        var stop = recorder.StopAsync(CancellationToken.None);

        jsRuntime.CompleteAcquisition();

        await Assert.ThrowsAsync<InvalidOperationException>(() => start);
        await stop;
        await using var laterRecording = await recorder.StartAsync(CancellationToken.None);

        Assert.Equal(1, jsRuntime.AcquireCallCount);
        Assert.Equal(1, jsRuntime.ConnectCallCount);
        Assert.True(jsRuntime.DisconnectCallCount >= 1);
    }

    [Fact]
    public async Task ReleaseAsync_DuringWarmup_ReleasesTheAcquiredSession()
    {
        var jsRuntime = new ControlledMicrophoneLifecycleJsRuntime();
        var recorder = MicrophoneTestRecorder.Create(jsRuntime);

        var warmup = recorder.RequestAccessAsync(CancellationToken.None);
        await jsRuntime.WaitForAcquisitionAsync();
        var release = recorder.ReleaseAsync(CancellationToken.None);

        jsRuntime.CompleteAcquisition();

        await Task.WhenAll(warmup, release);
        Assert.Equal(1, jsRuntime.AcquireCallCount);
        Assert.Equal(1, jsRuntime.ReleaseCallCount);
        Assert.Equal(0, jsRuntime.ConnectCallCount);
    }

    [Fact]
    public async Task ReleaseAsync_DuringPendingWarmup_HonorsTheCallerAndStillReleasesEventually()
    {
        var jsRuntime = new ControlledMicrophoneLifecycleJsRuntime();
        var recorder = MicrophoneTestRecorder.Create(jsRuntime);
        var warmup = recorder.RequestAccessAsync(CancellationToken.None);
        await jsRuntime.WaitForAcquisitionAsync();
        using var cancellation = new CancellationTokenSource();

        var release = recorder.ReleaseAsync(cancellation.Token);
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => release.WaitAsync(TimeSpan.FromSeconds(5)));
        jsRuntime.CompleteAcquisition();
        await recorder.ReleaseAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(5));
        await warmup;

        Assert.Equal(1, jsRuntime.ReleaseCallCount);
    }

    [Fact]
    public async Task StopAsync_DuringRelease_AwaitsTheTerminalReleaseAndReacquiresForTheNextStart()
    {
        var jsRuntime = ArrangeHeldBrowserRelease();
        var recorder = MicrophoneTestRecorder.Create(jsRuntime);
        await using var recording = await recorder.StartAsync(CancellationToken.None);

        var release = recorder.ReleaseAsync(CancellationToken.None);
        await jsRuntime.WaitForBrowserReleaseAsync();
        var stop = recorder.StopAsync(CancellationToken.None);
        jsRuntime.CompleteBrowserRelease();

        await Task.WhenAll(release, stop);
        await using var restarted = await recorder.StartAsync(CancellationToken.None);

        Assert.Equal(2, jsRuntime.AcquireCallCount);
        Assert.Equal(2, jsRuntime.ConnectCallCount);
        Assert.Equal(1, jsRuntime.ReleaseCallCount);
        Assert.Equal(recording.MimeType, restarted.MimeType);
    }

    [Fact]
    public async Task StartAsync_DuringRelease_IsRejectedUntilReleaseCompletionIsPublished()
    {
        var jsRuntime = ArrangeHeldBrowserRelease();
        var recorder = MicrophoneTestRecorder.Create(jsRuntime);
        await using var recording = await recorder.StartAsync(CancellationToken.None);

        var release = recorder.ReleaseAsync(CancellationToken.None);
        await jsRuntime.WaitForBrowserReleaseAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(() => recorder.StartAsync(CancellationToken.None));
        jsRuntime.CompleteBrowserRelease();
        await release;
        await using var restarted = await recorder.StartAsync(CancellationToken.None);

        Assert.Equal(2, jsRuntime.AcquireCallCount);
        Assert.Equal(2, jsRuntime.ConnectCallCount);
    }

    [Fact]
    public async Task StartAsync_WhenReleaseSupersedesConnect_LeavesCleanupWithTheCanonicalReleaseOwner()
    {
        var jsRuntime = new StalledFirstConnectJsRuntime();
        var recorder = MicrophoneTestRecorder.Create(jsRuntime);

        var start = recorder.StartAsync(CancellationToken.None);
        await jsRuntime.WaitForFirstConnectAsync();
        await Assert.ThrowsAsync<JSException>(() => recorder.ReleaseAsync(CancellationToken.None));

        jsRuntime.CompleteFirstConnect();
        await Assert.ThrowsAsync<InvalidOperationException>(() => start);
        Assert.Equal(1, jsRuntime.ReleaseCallCount);

        await recorder.ReleaseAsync(CancellationToken.None);
        await using var restarted = await recorder.StartAsync(CancellationToken.None);

        Assert.Equal(2, jsRuntime.ReleaseCallCount);
        Assert.Equal(2, jsRuntime.AcquireCallCount);
    }

    [Fact]
    public async Task StartAsync_WhenAnotherStartIsAcquiring_RejectsTheSecondStart()
    {
        var jsRuntime = new ControlledMicrophoneLifecycleJsRuntime();
        var recorder = MicrophoneTestRecorder.Create(jsRuntime);

        var first = recorder.StartAsync(CancellationToken.None);
        await jsRuntime.WaitForAcquisitionAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(() => recorder.StartAsync(CancellationToken.None));
        jsRuntime.CompleteAcquisition();
        await using var recording = await first;

        Assert.Equal(1, jsRuntime.AcquireCallCount);
        Assert.Equal(1, jsRuntime.ConnectCallCount);
    }

    [Fact]
    public async Task StopAsync_WithCancelledCallerToken_StillDisconnectsAndKeepsTheSessionReusable()
    {
        JSInterop.ArrangeAcquiredSession();
        JSInterop.Setup<string>("micRecorder.connect", _ => true).SetResult("audio/pcm;rate=16000");
        JSInterop.SetupVoid("micRecorder.disconnect", _ => true).SetVoidResult();
        JSInterop.Setup<bool>("micRecorder.isLive", _ => true).SetResult(true);
        var recorder = MicrophoneTestRecorder.Create(JSInterop.JSRuntime);
        await using var recording = await recorder.StartAsync(CancellationToken.None);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await recorder.StopAsync(cancellation.Token);
        await using var restarted = await recorder.StartAsync(CancellationToken.None);

        JSInterop.VerifyInvoke("micRecorder.acquire", calledTimes: 1);
        JSInterop.VerifyInvoke("micRecorder.connect", calledTimes: 2);
        JSInterop.VerifyInvoke("micRecorder.disconnect", calledTimes: 1);
        Assert.Equal(recording.MimeType, restarted.MimeType);
    }

    [Fact]
    public async Task StartAsync_WhenThePreviousDisconnectFailed_RetriesTheRetainedStop()
    {
        JSInterop.ArrangeAcquiredSession();
        JSInterop.Setup<string>("micRecorder.connect", _ => true).SetResult("audio/pcm;rate=16000");
        var disconnect = JSInterop.SetupVoid("micRecorder.disconnect", _ => true);
        disconnect.SetException(new JSException("disconnect failed"));
        JSInterop.Setup<bool>("micRecorder.isLive", _ => true).SetResult(true);
        var recorder = MicrophoneTestRecorder.Create(JSInterop.JSRuntime);
        await using var recording = await recorder.StartRecordingAsync(20, CancellationToken.None);

        await Assert.ThrowsAsync<JSException>(() => recording.StopAsync(CancellationToken.None).AsTask());
        disconnect.SetVoidResult();
        await using var restarted = await recorder.StartAsync(CancellationToken.None);

        JSInterop.VerifyInvoke("micRecorder.acquire", calledTimes: 1);
        JSInterop.VerifyInvoke("micRecorder.connect", calledTimes: 2);
        JSInterop.VerifyInvoke("micRecorder.disconnect", calledTimes: 2);
        Assert.Equal(recording.MimeType, restarted.MimeType);
    }

    [Fact]
    public async Task StartAsync_WhenSupersedingStopFailsDuringConnect_RetriesBeforeReturningTheFailure()
    {
        var jsRuntime = new StoppedDuringConnectJsRuntime();
        var recorder = MicrophoneTestRecorder.Create(jsRuntime);

        var start = recorder.StartAsync(CancellationToken.None);
        await jsRuntime.WaitForConnectAsync();
        await Assert.ThrowsAsync<JSException>(() => jsRuntime.EndBrowserSessionAsync());
        jsRuntime.CompleteConnect();

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => start.WaitAsync(TimeSpan.FromSeconds(5)));

        await using var next = await recorder.StartAsync(CancellationToken.None);

        Assert.Equal(2, jsRuntime.DisconnectCalls);
    }

    private static ControlledMicrophoneLifecycleJsRuntime ArrangeHeldBrowserRelease()
    {
        var jsRuntime = new ControlledMicrophoneLifecycleJsRuntime();
        jsRuntime.CompleteAcquisition();
        jsRuntime.HoldBrowserRelease();
        return jsRuntime;
    }
}

[CollectionDefinition(nameof(MicrophoneRecorderTestCollection))]
public sealed class MicrophoneRecorderTestCollection
{
}
