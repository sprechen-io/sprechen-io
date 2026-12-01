namespace Sprechen.Speech.App.CaptureRuntime.Services;

/// <summary>
/// Überführt Fehler und Abbrucharten in den Abschluss des aktuellen Aufnahmeversuchs,
/// damit Pausieren und die Ausgabe bereits erfasster Teilsprache ihre eigene Bedeutung behalten.
/// </summary>
internal sealed class ActiveCaptureTerminalSignal
{
    private readonly ActiveCaptureSlotStore _slotStore;

    internal ActiveCaptureTerminalSignal(ActiveCaptureSlotStore slotStore)
    {
        _slotStore = slotStore ?? throw new ArgumentNullException(nameof(slotStore));
    }

    internal void FailActiveCapture(Exception exception)
        => _slotStore.ApplyTerminal(CaptureAttemptTerminal.Failure(exception));

    internal void CancelActiveCapture(CaptureCancellationKind kind, CancellationToken cancellationToken)
    {
        _slotStore.ApplyTerminal(CaptureAttemptTerminal.Cancellation(kind, cancellationToken));
    }

    internal void CancelSlot(ActiveCaptureSlot activeSlot, CancellationToken cancellationToken)
    {
        _slotStore.Clear(activeSlot)?.TryCancel(cancellationToken);
    }

    internal void DisposeActiveCapture()
    {
        _slotStore.Clear()?.Dispose();
    }
}
