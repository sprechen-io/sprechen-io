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
    public Task CancelActiveCapture_WhenPauseRequested_FailsSlotWithPauseTerminalAndClearsStore()
        => AssertPauseTerminalAsync(beforeArming: false);

    [Fact]
    public Task CancelActiveCapture_WhenPauseRequestedBeforeArming_FailsReservedSlotAndClearsStore()
        => AssertPauseTerminalAsync(beforeArming: true);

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

    [Fact]
    public async Task Pause_DetachesSlotBeforeAdmissionCallbacksAndFinishesAfterTheyReturn()
    {
        var store = new ActiveCaptureSlotStore();
        var signal = new ActiveCaptureTerminalSignal(store);
        using var slot = ArmListeningSlot(store);
        using var caller = new CancellationTokenSource();
        slot.RegisterCancellation(caller.Token, signal.CancelSlot);
        using var admission = store.AdmitAttempt();
        var callbackStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseCallback = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var registration = admission.TerminalCancellation.Register(() =>
        {
            callbackStarted.SetResult();
            releaseCallback.Task.WaitAsync(TerminalWait).GetAwaiter().GetResult();
        });

        var pause = Task.Run(() => signal.CancelActiveCapture(CaptureCancellationKind.Paused, CancellationToken.None));
        try
        {
            await callbackStarted.Task.WaitAsync(TerminalWait);
            Assert.Throws<VoiceInputPausedException>(admission.ThrowIfInvalid);
            Assert.Null(store.Clear());
            using var replacement = ArmListeningSlot(store);

            await caller.CancelAsync().WaitAsync(TerminalWait);

            Assert.False(slot.CaptureTask.IsCompleted);
            Assert.False(replacement.CaptureTask.IsCompleted);
            Assert.Same(replacement, store.Clear());
        }
        finally
        {
            releaseCallback.TrySetResult();
            await pause.WaitAsync(TerminalWait);
        }

        await Assert.ThrowsAsync<VoiceInputPausedException>(() => WaitForSlotTerminalAsync(slot));
    }

    private static async Task AssertPauseTerminalAsync(bool beforeArming)
    {
        var store = new ActiveCaptureSlotStore();
        var signal = new ActiveCaptureTerminalSignal(store);
        var attemptId = beforeArming ? store.BeginAttempt() : 0;
        using var armedSlot = beforeArming ? null : ArmListeningSlot(store);

        CancelThenFail(signal.CancelActiveCapture, signal.FailActiveCapture, CaptureCancellationKind.Paused, CancellationToken.None);

        using var reservedSlot = beforeArming ? ArmListeningSlot(store, attemptId) : null;
        var actual = await Assert.ThrowsAsync<VoiceInputPausedException>(
            () => WaitForSlotTerminalAsync((reservedSlot ?? armedSlot)!));
        Assert.Equal(VoiceInputPausedException.ErrorCode, actual.Code);
        Assert.Null(store.Clear());
    }
}
