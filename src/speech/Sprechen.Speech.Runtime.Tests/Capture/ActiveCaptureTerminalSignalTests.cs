using static Sprechen.Speech.Runtime.Tests.Capture.CaptureTerminalTestSetup;

namespace Sprechen.Speech.Runtime.Tests.Capture;

public sealed class ActiveCaptureTerminalSignalTests
{
    [Fact]
    public async Task FailActiveCapture_WhenSlotIsActive_FailsSlotAndClearsStore()
    {
        var store = new ActiveCaptureSlotStore();
        var signal = new ActiveCaptureTerminalSignal(store);
        using var slot = ArmListeningSlot(store);
        var failure = new InvalidOperationException("forced failure");

        FailThenAbort(signal.FailActiveCapture, signal.CancelActiveCapture, failure);

        await AssertSlotFailedWithAsync(slot, failure);
    }

    [Fact]
    public async Task CancelActiveCapture_WhenAbortRequested_CancelsSlotAndClearsStore()
    {
        var store = new ActiveCaptureSlotStore();
        var signal = new ActiveCaptureTerminalSignal(store);
        using var slot = ArmListeningSlot(store);
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        CancelThenFail(signal.CancelActiveCapture, signal.FailActiveCapture, CaptureCancellationKind.Abort, cancellation.Token);

        await AssertSlotCanceledAsync(slot);
    }

    [Fact]
    public async Task CancelActiveCapture_WhenPauseRequested_FailsSlotWithPauseTerminalAndClearsStore()
    {
        var store = new ActiveCaptureSlotStore();
        var signal = new ActiveCaptureTerminalSignal(store);
        using var slot = ArmListeningSlot(store);

        CancelThenFail(signal.CancelActiveCapture, signal.FailActiveCapture, CaptureCancellationKind.Paused, CancellationToken.None);

        var actual = await Assert.ThrowsAsync<VoiceInputPausedException>(
            () => WaitForSlotTerminalAsync(slot));
        Assert.Equal(VoiceInputPausedException.ErrorCode, actual.Code);
    }

    [Fact]
    public async Task FailActiveCapture_BeforeArming_FailsTheReservedAttemptWhenItArms()
    {
        var store = new ActiveCaptureSlotStore();
        var signal = new ActiveCaptureTerminalSignal(store);
        var attemptId = store.BeginAttempt();
        var failure = new InvalidOperationException("session ended before arming");

        signal.FailActiveCapture(failure);
        using var slot = ArmListeningSlot(store, attemptId);

        await AssertSlotFailedWithAsync(slot, failure);
    }

    [Fact]
    public async Task CancelActiveCapture_BeforeArming_CancelsTheReservedAttemptWhenItArms()
    {
        var store = new ActiveCaptureSlotStore();
        var signal = new ActiveCaptureTerminalSignal(store);
        var attemptId = store.BeginAttempt();

        signal.CancelActiveCapture(CaptureCancellationKind.Abort, CancellationToken.None);
        using var slot = ArmListeningSlot(store, attemptId);

        await AssertSlotCanceledAsync(slot);
    }

    [Fact]
    public void CancelActiveCapture_WhenNoSlotIsActive_IsExplicitNoOp()
    {
        var signal = new ActiveCaptureTerminalSignal(new ActiveCaptureSlotStore());

        signal.CancelActiveCapture(CaptureCancellationKind.Abort, CancellationToken.None);
        signal.CancelActiveCapture(CaptureCancellationKind.Drain, CancellationToken.None);
        signal.CancelActiveCapture(CaptureCancellationKind.Paused, CancellationToken.None);
        signal.FailActiveCapture(new InvalidOperationException("ignored"));
    }

    [Fact]
    public void Admission_PreservesTheFirstTerminalThatInvalidatedIt()
    {
        var store = new ActiveCaptureSlotStore();
        var signal = new ActiveCaptureTerminalSignal(store);
        var admission = store.AdmitAttempt();

        signal.CancelActiveCapture(CaptureCancellationKind.Abort, CancellationToken.None);
        signal.CancelActiveCapture(CaptureCancellationKind.Paused, CancellationToken.None);

        Assert.Throws<OperationCanceledException>(admission.ThrowIfInvalid);
        Assert.Throws<OperationCanceledException>(() => store.BeginAttempt(admission));
    }
}
