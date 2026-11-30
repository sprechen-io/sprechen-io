using static Sprechen.Speech.Runtime.Tests.Capture.CaptureTerminalTestSetup;

namespace Sprechen.Speech.Runtime.Tests.Capture;

public sealed class ActiveSegmentTerminalSignalTests
{
    [Fact]
    public async Task FailActiveCapture_WhenSlotIsActive_FailsSlotAndClearsStore()
    {
        var store = new ActiveSegmentSlotStore();
        var signal = new ActiveSegmentTerminalSignal(store);
        using var slot = store.Arm(CreateSlotSegmenter());
        var failure = new InvalidOperationException("forced failure");

        FailThenAbort(signal.FailActiveCapture, signal.CancelActiveCapture, failure);

        await AssertSlotFailedWithAsync(slot, failure);
    }

    [Fact]
    public async Task CancelActiveCapture_WhenAbortRequested_CancelsSlotAndClearsStore()
    {
        var store = new ActiveSegmentSlotStore();
        var signal = new ActiveSegmentTerminalSignal(store);
        using var slot = store.Arm(CreateSlotSegmenter());
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        CancelThenFail(signal.CancelActiveCapture, signal.FailActiveCapture, CaptureCancellationKind.Abort, cancellation.Token);

        await AssertSlotCanceledAsync(slot);
    }

    [Fact]
    public async Task CancelSlot_OnlyCancelsAndClearsTheCurrentSlot()
    {
        var store = new ActiveSegmentSlotStore();
        var signal = new ActiveSegmentTerminalSignal(store);
        using var staleSlot = store.Arm(CreateSlotSegmenter());
        using var currentSlot = store.Arm(CreateSlotSegmenter());
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        signal.CancelSlot(staleSlot, cancellation.Token);

        Assert.False(staleSlot.CaptureTask.IsCompleted);
        Assert.False(currentSlot.CaptureTask.IsCompleted);

        signal.CancelSlot(currentSlot, cancellation.Token);

        Assert.True(currentSlot.CaptureTask.IsCanceled);
        var exception = await Assert.ThrowsAsync<TaskCanceledException>(() => currentSlot.CaptureTask);
        Assert.Equal(cancellation.Token, exception.CancellationToken);
        Assert.Null(store.Clear());
    }

    [Fact]
    public async Task FailActiveCapture_BeforeArming_FailsTheReservedAttemptWhenItArms()
    {
        var store = new ActiveSegmentSlotStore();
        var signal = new ActiveSegmentTerminalSignal(store);
        var attemptId = store.BeginAttempt();
        var failure = new InvalidOperationException("session ended before segment arming");

        signal.FailActiveCapture(failure);
        using var slot = store.Arm(CreateSlotSegmenter(), attemptId);

        await AssertSlotFailedWithAsync(slot, failure);
    }

    [Fact]
    public async Task CancelActiveCapture_BeforeArming_CancelsTheReservedAttemptWhenItArms()
    {
        var store = new ActiveSegmentSlotStore();
        var signal = new ActiveSegmentTerminalSignal(store);
        var attemptId = store.BeginAttempt();

        signal.CancelActiveCapture(CaptureCancellationKind.Abort, CancellationToken.None);
        using var slot = store.Arm(CreateSlotSegmenter(), attemptId);

        await AssertSlotCanceledAsync(slot);
    }

    [Fact]
    public void CancelActiveCapture_WhenNoSlotIsActive_IsExplicitNoOp()
    {
        var signal = new ActiveSegmentTerminalSignal(new ActiveSegmentSlotStore());

        signal.CancelActiveCapture(CaptureCancellationKind.Abort, CancellationToken.None);
        signal.CancelActiveCapture(CaptureCancellationKind.Drain, CancellationToken.None);
        signal.FailActiveCapture(new InvalidOperationException("ignored"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Pause_CancelsActiveOrReservedSegmentWithSuppliedToken(bool beforeArming)
    {
        var store = new ActiveSegmentSlotStore();
        var signal = new ActiveSegmentTerminalSignal(store);
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();
        var attemptId = beforeArming ? store.BeginAttempt() : 0;
        using var armedSlot = beforeArming ? null : store.Arm(CreateSlotSegmenter());

        CancelThenFail(signal.CancelActiveCapture, signal.FailActiveCapture, CaptureCancellationKind.Paused, cancellation.Token);

        using var reservedSlot = beforeArming ? store.Arm(CreateSlotSegmenter(), attemptId) : null;
        var failure = await Assert.ThrowsAsync<TaskCanceledException>(
            () => WaitForSlotTerminalAsync((reservedSlot ?? armedSlot)!));
        Assert.Equal(cancellation.Token, failure.CancellationToken);
        Assert.Null(store.Clear());
    }
}
