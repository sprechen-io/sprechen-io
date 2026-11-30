namespace Sprechen.Speech.App.CaptureRuntime.Services;

/// <summary>
/// Bewahrt Fehler oder Abbruch eines Aufnahmeversuchs, bis sein Platz abgeschlossen
/// oder der Ungültigkeitsgrund seiner Zulassung ausgelöst werden kann.
/// </summary>
internal sealed class CaptureAttemptTerminal
{
    private readonly Exception? _failure;
    private readonly CaptureCancellationKind _cancellationKind;
    private readonly CancellationToken _cancellationToken;

    private CaptureAttemptTerminal(Exception exception)
    {
        _failure = exception ?? throw new ArgumentNullException(nameof(exception));
    }

    private CaptureAttemptTerminal(
        CaptureCancellationKind cancellationKind,
        CancellationToken cancellationToken)
    {
        _cancellationKind = cancellationKind;
        _cancellationToken = cancellationToken;
    }

    internal static CaptureAttemptTerminal Failure(Exception exception) => new(exception);

    internal static CaptureAttemptTerminal Cancellation(
        CaptureCancellationKind cancellationKind,
        CancellationToken cancellationToken) => new(cancellationKind, cancellationToken);

    internal void Complete(CaptureSlot? slot)
    {
        if (slot is null)
        {
            return;
        }

        if (_failure is not null)
        {
            slot.TryFail(_failure);
            return;
        }

        if (_cancellationKind == CaptureCancellationKind.Paused)
        {
            slot.TryFail(new VoiceInputPausedException());
            return;
        }

        if (_cancellationKind == CaptureCancellationKind.Drain)
        {
            var partial = slot.FlushPartial();
            if (partial is not null)
            {
                slot.TryComplete(partial);
                return;
            }
        }

        slot.TryCancel(_cancellationToken);
    }

    internal void Throw()
    {
        if (_failure is not null)
        {
            throw _failure;
        }

        if (_cancellationKind == CaptureCancellationKind.Paused)
        {
            throw new VoiceInputPausedException();
        }

        throw new OperationCanceledException(_cancellationToken);
    }
}
