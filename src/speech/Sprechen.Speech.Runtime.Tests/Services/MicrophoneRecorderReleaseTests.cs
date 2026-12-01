using Bunit;
using Microsoft.JSInterop;

namespace Sprechen.Speech.Runtime.Tests.Services;

[Collection(nameof(MicrophoneRecorderTestCollection))]
public sealed class MicrophoneRecorderReleaseTests : TestContext
{
    [Fact]
    public async Task ReleaseAsync_InvokesMicRecorderRelease()
    {
        JSInterop.ArrangeAcquiredSession();
        JSInterop.SetupVoid("micRecorder.release", _ => true).SetVoidResult();

        var recorder = MicrophoneTestRecorder.Create(JSInterop.JSRuntime);

        await recorder.RequestAccessAsync(CancellationToken.None);
        await recorder.ReleaseAsync(CancellationToken.None);

        JSInterop.VerifyInvoke("micRecorder.release", calledTimes: 1);
    }

    [Fact]
    public async Task ReleaseAsync_WhenBrowserContextIsGone_TreatsTheSessionAsReleased()
    {
        JSInterop.ArrangeAcquiredSession();
        JSInterop.SetupVoid("micRecorder.release", _ => true)
            .SetException(new JSDisconnectedException("browser context is gone"));

        var recorder = MicrophoneTestRecorder.Create(JSInterop.JSRuntime);

        await recorder.RequestAccessAsync(CancellationToken.None);
        await recorder.ReleaseAsync(CancellationToken.None);
    }

    [Fact]
    public async Task ReleaseAsync_WhenTeardownFails_RetainsTheSessionForRetry()
    {
        JSInterop.ArrangeAcquiredSession();
        var release = JSInterop.SetupVoid("micRecorder.release", _ => true);
        release.SetException(new JSException("teardown failed"));
        JSInterop.Setup<bool>("micRecorder.isLive", _ => true).SetResult(true);
        var logger = new RecordingLogger<MicrophoneRecorder>();
        var recorder = MicrophoneTestRecorder.Create(JSInterop.JSRuntime, logger);

        await recorder.RequestAccessAsync(CancellationToken.None);
        await Assert.ThrowsAsync<JSException>(() => recorder.ReleaseAsync(CancellationToken.None));
        var reacquisitionFailure = await Assert.ThrowsAsync<MicrophoneAcquisitionException>(
            () => recorder.RequestAccessAsync(CancellationToken.None));
        Assert.Equal(MicrophoneAcquisitionFailureCode.Unavailable, reacquisitionFailure.Code);
        Assert.IsType<JSException>(reacquisitionFailure.InnerException);
        Assert.DoesNotContain(
            logger.Entries,
            entry => entry.Message.Contains("fully released", StringComparison.Ordinal));

        release.SetVoidResult();
        await recorder.ReleaseAsync(CancellationToken.None);
        await recorder.RequestAccessAsync(CancellationToken.None);

        Assert.Equal(
            3,
            JSInterop.Invocations.Count(invocation => invocation.Identifier == "micRecorder.release"));
        Assert.Contains(
            logger.Entries,
            entry => entry.Message.Contains("fully released", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ReleaseAsync_WhenTeardownFailsAndSessionLooksLive_RetriesBeforeNextStart()
    {
        var acquisition = JSInterop.ArrangeAcquiredSession();
        JSInterop.Setup<string>("micRecorder.connect", _ => true).SetResult("audio/pcm;rate=16000");
        JSInterop.SetupVoid("micRecorder.disconnect", _ => true).SetVoidResult();
        var release = JSInterop.SetupVoid("micRecorder.release", _ => true);
        release.SetException(new JSException("teardown failed"));
        JSInterop.Setup<bool>("micRecorder.isLive", _ => true).SetResult(true);
        var recorder = MicrophoneTestRecorder.Create(JSInterop.JSRuntime);

        await recorder.RequestAccessAsync(CancellationToken.None);
        await Assert.ThrowsAsync<JSException>(() => recorder.ReleaseAsync(CancellationToken.None));
        release.SetVoidResult();
        acquisition.SetResult(new MicrophoneAcquisitionDto { SessionId = "2" });

        await using var restarted = await recorder.StartAsync(CancellationToken.None);

        JSInterop.VerifyInvoke("micRecorder.release", calledTimes: 2);
        JSInterop.VerifyInvoke("micRecorder.acquire", calledTimes: 2);
        JSInterop.VerifyNotInvoke("micRecorder.isLive");
    }

    [Fact]
    public async Task ReleaseAsync_WhenTeardownFails_EndsTheDisconnectedRecording()
    {
        JSInterop.ArrangeAcquiredSession();
        JSInterop.Setup<string>("micRecorder.connect", _ => true)
            .SetResult("audio/pcm;rate=16000");
        var release = JSInterop.SetupVoid("micRecorder.release", _ => true);
        release.SetException(new JSException("teardown failed"));
        var recorder = MicrophoneTestRecorder.Create(JSInterop.JSRuntime);
        var recording = await recorder.StartRecordingAsync(20, CancellationToken.None);

        await Assert.ThrowsAsync<JSException>(() => recorder.ReleaseAsync(CancellationToken.None));

        Assert.True(recording.Completion.IsCompleted);
        Assert.True(recording.IsDisposed);

        release.SetVoidResult();
        await recorder.ReleaseAsync(CancellationToken.None);
    }

    [Fact]
    public async Task ReleaseAsync_WhenTeardownFails_AllowsStartAfterDeadSessionReacquisition()
    {
        var acquisition = JSInterop.ArrangeAcquiredSession();
        JSInterop.Setup<string>("micRecorder.connect", _ => true)
            .SetResult("audio/pcm;rate=16000");
        JSInterop.SetupVoid("micRecorder.disconnect", _ => true).SetVoidResult();
        var isLive = JSInterop.Setup<bool>("micRecorder.isLive", _ => true);
        isLive.SetResult(false);
        var release = JSInterop.SetupVoid("micRecorder.release", _ => true);
        release.SetException(new JSException("teardown failed"));
        var recorder = MicrophoneTestRecorder.Create(JSInterop.JSRuntime);
        var first = await recorder.StartRecordingAsync(20, CancellationToken.None);

        await Assert.ThrowsAsync<JSException>(() => recorder.ReleaseAsync(CancellationToken.None));
        Assert.True(first.Completion.IsCompleted);
        release.SetVoidResult();
        acquisition.SetResult(new MicrophoneAcquisitionDto { SessionId = "2" });

        await recorder.RequestAccessAsync(CancellationToken.None);
        isLive.SetResult(true);
        await using var restarted = await recorder.StartAsync(CancellationToken.None);

        Assert.Equal(first.MimeType, restarted.MimeType);
        JSInterop.VerifyInvoke("micRecorder.release", calledTimes: 2);
        JSInterop.VerifyInvoke("micRecorder.acquire", calledTimes: 2);
    }

    [Fact]
    public async Task ReleaseAsync_WithCancelledCallerToken_StillReleasesTheBrowserSession()
    {
        JSInterop.ArrangeAcquiredSession();
        JSInterop.SetupVoid("micRecorder.release", _ => true).SetVoidResult();
        var recorder = MicrophoneTestRecorder.Create(JSInterop.JSRuntime);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await recorder.RequestAccessAsync(CancellationToken.None);
        await recorder.ReleaseAsync(cancellation.Token);

        JSInterop.VerifyInvoke("micRecorder.release", calledTimes: 1);
    }

    [Fact]
    public async Task ReleaseAsync_AfterRecordingDisposeFailure_DisposesTheCallbackReference()
    {
        JSInterop.ArrangeAcquiredSession();
        JSInterop.Setup<string>("micRecorder.connect", _ => true).SetResult("audio/pcm;rate=16000");
        JSInterop.SetupVoid("micRecorder.disconnect", _ => true)
            .SetException(new JSException("disconnect failed"));
        JSInterop.SetupVoid("micRecorder.release", _ => true).SetVoidResult();
        var recorder = MicrophoneTestRecorder.Create(JSInterop.JSRuntime);
        var recording = await recorder.StartRecordingAsync(20, CancellationToken.None);

        await Assert.ThrowsAsync<JSException>(() => recording.DisposeAsync().AsTask());
        Assert.False(recording.IsDisposed);

        await recorder.ReleaseAsync(CancellationToken.None);

        Assert.True(recording.IsDisposed);
        JSInterop.VerifyInvoke("micRecorder.release", calledTimes: 1);
    }

    [Fact]
    public async Task RequestAccessAsync_AfterRelease_ReportsTheFullyReleasedInterval()
    {
        JSInterop.ArrangeAcquiredSession();
        JSInterop.SetupVoid("micRecorder.release", _ => true).SetVoidResult();
        var logger = new RecordingLogger<MicrophoneRecorder>();
        var recorder = MicrophoneTestRecorder.Create(JSInterop.JSRuntime, logger);

        await recorder.RequestAccessAsync(CancellationToken.None);
        await recorder.ReleaseAsync(CancellationToken.None);
        await recorder.RequestAccessAsync(CancellationToken.None);

        Assert.Contains(
            logger.Entries,
            entry => entry.Message.Contains("fully released", StringComparison.Ordinal));
    }
}
