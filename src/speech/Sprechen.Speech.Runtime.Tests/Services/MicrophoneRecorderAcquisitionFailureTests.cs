using Bunit;
using Microsoft.JSInterop;

namespace Sprechen.Speech.Runtime.Tests.Services;

[Collection(nameof(MicrophoneRecorderTestCollection))]
public sealed class MicrophoneRecorderAcquisitionFailureTests : TestContext
{
    [Fact]
    public async Task StartAsync_WhenConnectAndReleaseFail_QuarantinesTheSessionUntilReleaseRetry()
    {
        var acquisition = JSInterop.ArrangeAcquiredSession();
        JSInterop.Setup<string>("micRecorder.connect", _ => true).SetException(new JSException("connect failed"));
        var release = JSInterop.SetupVoid("micRecorder.release", _ => true);
        release.SetException(new JSException("release failed"));
        var recorder = MicrophoneTestRecorder.Create(JSInterop.JSRuntime);

        var failure = await Assert.ThrowsAsync<MicrophoneAcquisitionException>(
            () => recorder.StartAsync(CancellationToken.None));
        Assert.Equal(MicrophoneAcquisitionFailureCode.Unavailable, failure.Code);
        var cleanupFailure = Assert.IsType<AggregateException>(failure.InnerException);
        Assert.Equal(2, cleanupFailure.InnerExceptions.Count);
        var retryFailure = await Assert.ThrowsAsync<MicrophoneAcquisitionException>(
            () => recorder.RequestAccessAsync(CancellationToken.None));
        Assert.Equal(MicrophoneAcquisitionFailureCode.Unavailable, retryFailure.Code);
        Assert.IsType<JSException>(retryFailure.InnerException);
        release.SetVoidResult();
        acquisition.SetResult(new MicrophoneAcquisitionDto { SessionId = "2" });
        await recorder.RequestAccessAsync(CancellationToken.None);

        JSInterop.VerifyInvoke("micRecorder.release", calledTimes: 3);
        JSInterop.VerifyInvoke("micRecorder.acquire", calledTimes: 2);
    }

    [Fact]
    public async Task StartAsync_WhenBrowserConnectFails_PublishesUnavailableAfterCleanup()
    {
        JSInterop.ArrangeAcquiredSession();
        JSInterop.Setup<string>("micRecorder.connect", _ => true)
            .SetException(new JSException("MIC_SESSION_NOT_LIVE"));
        JSInterop.SetupVoid("micRecorder.release", _ => true).SetVoidResult();
        var recorder = MicrophoneTestRecorder.Create(JSInterop.JSRuntime);

        var failure = await Assert.ThrowsAsync<MicrophoneAcquisitionException>(
            () => recorder.StartAsync(CancellationToken.None));

        Assert.Equal(MicrophoneAcquisitionFailureCode.Unavailable, failure.Code);
        Assert.IsType<JSException>(failure.InnerException);
        JSInterop.VerifyInvoke("micRecorder.release", calledTimes: 1);
    }

    [Theory]
    [InlineData("NotFoundError", MicrophoneAcquisitionFailureCode.DeviceNotFound)]
    [InlineData("DevicesNotFoundError", MicrophoneAcquisitionFailureCode.DeviceNotFound)]
    [InlineData("OverconstrainedError", MicrophoneAcquisitionFailureCode.DeviceNotFound)]
    [InlineData("NotAllowedError", MicrophoneAcquisitionFailureCode.PermissionDenied)]
    [InlineData("PermissionDeniedError", MicrophoneAcquisitionFailureCode.PermissionDenied)]
    [InlineData("SecurityError", MicrophoneAcquisitionFailureCode.PermissionDenied)]
    public async Task RequestAccessAsync_MapsTheTypedBrowserErrorNameToAnApplicationCode(
        string browserErrorName,
        MicrophoneAcquisitionFailureCode expectedCode)
    {
        JSInterop.Setup<MicrophoneAcquisitionDto>("micRecorder.acquire", _ => true)
            .SetResult(new MicrophoneAcquisitionDto { ErrorName = browserErrorName });
        var recorder = MicrophoneTestRecorder.Create(JSInterop.JSRuntime);

        var exception = await Assert.ThrowsAsync<MicrophoneAcquisitionException>(
            () => recorder.RequestAccessAsync(CancellationToken.None));

        Assert.Equal(expectedCode, exception.Code);
    }

    public static TheoryData<string?, string?> MalformedAcquisitionResults => new()
    {
        { null, null },
        { "", null },
        { null, " " }
    };

    [Theory]
    [MemberData(nameof(MalformedAcquisitionResults))]
    public async Task RequestAccessAsync_RejectsMalformedAcquisitionResults(
        string? sessionId,
        string? errorName)
    {
        JSInterop.Setup<MicrophoneAcquisitionDto>("micRecorder.acquire", _ => true)
            .SetResult(new MicrophoneAcquisitionDto { SessionId = sessionId, ErrorName = errorName });
        var recorder = MicrophoneTestRecorder.Create(JSInterop.JSRuntime);

        var exception = await Assert.ThrowsAsync<MicrophoneAcquisitionException>(
            () => recorder.RequestAccessAsync(CancellationToken.None));

        Assert.Equal(MicrophoneAcquisitionFailureCode.Unavailable, exception.Code);
        Assert.Equal(
            "The microphone acquisition result is malformed.",
            Assert.IsType<InvalidOperationException>(exception.InnerException).Message);
    }

    [Fact]
    public async Task RequestAccessAsync_WhenMalformedResultContainsSession_ReleasesBeforePublishingFailure()
    {
        var acquisition = JSInterop.Setup<MicrophoneAcquisitionDto>("micRecorder.acquire", _ => true);
        acquisition.SetResult(new MicrophoneAcquisitionDto { SessionId = "1", ErrorName = "NotAllowedError" });
        JSInterop.SetupVoid("micRecorder.release", invocation => invocation.Arguments[0] is string sessionId && sessionId == "1")
            .SetVoidResult();
        var recorder = MicrophoneTestRecorder.Create(JSInterop.JSRuntime);

        var exception = await Assert.ThrowsAsync<MicrophoneAcquisitionException>(
            () => recorder.RequestAccessAsync(CancellationToken.None));
        acquisition.SetResult(new MicrophoneAcquisitionDto { SessionId = "2" });
        await recorder.RequestAccessAsync(CancellationToken.None);

        Assert.Equal(MicrophoneAcquisitionFailureCode.Unavailable, exception.Code);
        Assert.Equal(
            "The microphone acquisition result is malformed.",
            Assert.IsType<InvalidOperationException>(exception.InnerException).Message);
        JSInterop.VerifyInvoke("micRecorder.release", calledTimes: 1);
        Assert.Equal(
            2,
            JSInterop.Invocations.Count(invocation => invocation.Identifier == "micRecorder.acquire"));
    }

    [Fact]
    public async Task RequestAccessAsync_WhenMalformedSessionReleaseFails_QuarantinesItUntilReleaseRetry()
    {
        var acquisition = JSInterop.Setup<MicrophoneAcquisitionDto>("micRecorder.acquire", _ => true);
        acquisition.SetResult(new MicrophoneAcquisitionDto { SessionId = "1", ErrorName = " " });
        var release = JSInterop.SetupVoid("micRecorder.release", _ => true);
        release.SetException(new JSException("teardown failed"));
        var recorder = MicrophoneTestRecorder.Create(JSInterop.JSRuntime);

        var malformedFailure = await Assert.ThrowsAsync<MicrophoneAcquisitionException>(
            () => recorder.RequestAccessAsync(CancellationToken.None));
        Assert.Equal(MicrophoneAcquisitionFailureCode.Unavailable, malformedFailure.Code);
        Assert.IsType<AggregateException>(malformedFailure.InnerException);
        var retryFailure = await Assert.ThrowsAsync<MicrophoneAcquisitionException>(
            () => recorder.RequestAccessAsync(CancellationToken.None));
        Assert.Equal(MicrophoneAcquisitionFailureCode.Unavailable, retryFailure.Code);
        Assert.IsType<JSException>(retryFailure.InnerException);
        release.SetVoidResult();
        acquisition.SetResult(new MicrophoneAcquisitionDto { SessionId = "2" });
        await recorder.RequestAccessAsync(CancellationToken.None);

        JSInterop.VerifyInvoke("micRecorder.release", calledTimes: 3);
        Assert.Equal(
            2,
            JSInterop.Invocations.Count(invocation => invocation.Identifier == "micRecorder.acquire"));
    }

    [Fact]
    public async Task RequestAccessAsync_RejectsNullAcquisitionResult()
    {
        JSInterop.Setup<MicrophoneAcquisitionDto>("micRecorder.acquire", _ => true).SetResult(null!);
        var recorder = MicrophoneTestRecorder.Create(JSInterop.JSRuntime);

        var exception = await Assert.ThrowsAsync<MicrophoneAcquisitionException>(
            () => recorder.RequestAccessAsync(CancellationToken.None));

        Assert.Equal(MicrophoneAcquisitionFailureCode.Unavailable, exception.Code);
        Assert.Equal(
            "The microphone acquisition result is malformed.",
            Assert.IsType<InvalidOperationException>(exception.InnerException).Message);
    }

    [Fact]
    public async Task RequestAccessAsync_AfterAcquisitionFailure_RetriesWithAFreshAcquisition()
    {
        var acquisition = JSInterop.Setup<MicrophoneAcquisitionDto>("micRecorder.acquire", _ => true);
        acquisition.SetException(new JSException("NotReadableError: device busy"));
        var recorder = MicrophoneTestRecorder.Create(JSInterop.JSRuntime);

        var failure = await Assert.ThrowsAsync<MicrophoneAcquisitionException>(
            () => recorder.RequestAccessAsync(CancellationToken.None));
        Assert.Equal(MicrophoneAcquisitionFailureCode.Unavailable, failure.Code);
        Assert.IsType<JSException>(failure.InnerException);
        acquisition.SetResult(new MicrophoneAcquisitionDto { SessionId = "2" });

        await recorder.RequestAccessAsync(CancellationToken.None);

        Assert.Equal(
            2,
            JSInterop.Invocations.Count(invocation => invocation.Identifier == "micRecorder.acquire"));
    }
}
