using Bunit;
using Microsoft.JSInterop;

namespace Sprechen.Speech.Runtime.Tests.Services;

[Collection(nameof(MicrophoneRecorderTestCollection))]
public sealed class MicrophoneRecorderWakeFailureTests : TestContext
{
    [Fact]
    public async Task BrowserConnectCancellationWithoutCallerCancellation_ReachesWakeAsUnavailable()
    {
        JSInterop.ArrangeAcquiredSession();
        JSInterop.Setup<string>("micRecorder.connect", _ => true)
            .SetException(new OperationCanceledException("browser connect canceled"));
        JSInterop.SetupVoid("micRecorder.release", _ => true).SetVoidResult();
        var recorder = MicrophoneTestRecorder.Create(JSInterop.JSRuntime);

        var outcome = await CaptureWakeUtteranceAsync(recorder, "connect-cancellation");

        Assert.True(outcome.Failed);
        Assert.Equal(WakeCaptureUnavailableReason.Unavailable, outcome.UnavailableReason);
        JSInterop.VerifyInvoke("micRecorder.release", calledTimes: 1);
    }

    [Fact]
    public async Task BrowserGateFailureDuringAcquisition_ReachesWakeAsUnavailable()
    {
        JSInterop.ArrangeAcquiredSession();
        JSInterop.SetupVoid("micRecorder.setMicGate", _ => true)
            .SetException(new JSException("gate failed"));
        JSInterop.SetupVoid("micRecorder.release", _ => true).SetVoidResult();
        var recorder = MicrophoneTestRecorder.Create(JSInterop.JSRuntime);
        await recorder.SetMicGateAsync(false, CancellationToken.None);

        var outcome = await CaptureWakeUtteranceAsync(recorder, "gate-failure");

        Assert.True(outcome.Failed);
        Assert.Equal(WakeCaptureUnavailableReason.Unavailable, outcome.UnavailableReason);
        JSInterop.VerifyInvoke("micRecorder.release", calledTimes: 1);
    }

    [Fact]
    public async Task BrowserAcquireFailure_ReachesWakeAsUnavailable()
    {
        JSInterop.Setup<MicrophoneAcquisitionDto>("micRecorder.acquire", _ => true)
            .SetException(new JSException("acquire failed"));
        var recorder = MicrophoneTestRecorder.Create(JSInterop.JSRuntime);

        var outcome = await CaptureWakeUtteranceAsync(recorder, "acquire-failure");

        Assert.True(outcome.Failed);
        Assert.Equal(WakeCaptureUnavailableReason.Unavailable, outcome.UnavailableReason);
    }

    [Fact]
    public async Task PartialBrowserAcquisitionFailure_ReachesWakeAsUnavailableAfterRelease()
    {
        JSInterop.Setup<MicrophoneAcquisitionDto>("micRecorder.acquire", _ => true)
            .SetResult(new MicrophoneAcquisitionDto
            {
                SessionId = "1",
                ErrorName = "NotAllowedError",
            });
        JSInterop.SetupVoid("micRecorder.release", _ => true).SetVoidResult();
        var recorder = MicrophoneTestRecorder.Create(JSInterop.JSRuntime);

        var outcome = await CaptureWakeUtteranceAsync(recorder, "partial-acquisition");

        Assert.True(outcome.Failed);
        Assert.Equal(WakeCaptureUnavailableReason.Unavailable, outcome.UnavailableReason);
        JSInterop.VerifyInvoke("micRecorder.release", calledTimes: 1);
    }

    private static ValueTask<WakeCaptureCycleOutcome> CaptureWakeUtteranceAsync(
        MicrophoneRecorder recorder,
        string correlationId)
    {
        var captureClient = new RecorderBackedCaptureClient(recorder);
        var phase = new WakeUtteranceCapturePhase(NoOpWakeWordTelemetrySink.Instance, correlationId);
        return phase.CaptureAsync(new CaptureClientSegmentStreamSource(captureClient), CancellationToken.None);
    }
}
