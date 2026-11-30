namespace Sprechen.Speech.App.CaptureRuntime.Services;

/// <summary>
/// Schließt aktive oder vorbereitete Segmentversuche bei Fehler und Abbruch ab,
/// damit beim Leeren bereits erfasste Teilsprache noch als Ergebnis ausgegeben werden kann.
/// </summary>
internal sealed class ActiveSegmentTerminalSignal
{
    private readonly ActiveSegmentSlotStore _slotStore;

    internal ActiveSegmentTerminalSignal(ActiveSegmentSlotStore slotStore)
    {
        _slotStore = slotStore ?? throw new ArgumentNullException(nameof(slotStore));
    }

    internal void FailActiveCapture(Exception exception)
        => _slotStore.ApplyTerminal(CaptureAttemptTerminal.Failure(exception));

    internal void CancelActiveCapture(CaptureCancellationKind kind, CancellationToken cancellationToken)
    {
        var terminalKind = kind == CaptureCancellationKind.Paused ? CaptureCancellationKind.Abort : kind;
        _slotStore.ApplyTerminal(CaptureAttemptTerminal.Cancellation(terminalKind, cancellationToken));
    }

    internal void CancelSlot(ActiveSegmentSlot activeSlot, CancellationToken cancellationToken)
    {
        _slotStore.Clear(activeSlot)?.TryCancel(cancellationToken);
    }

    internal void DisposeActiveSegment()
    {
        _slotStore.Clear()?.Dispose();
    }
}
