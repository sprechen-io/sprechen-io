using Microsoft.Extensions.Logging;

namespace Sprechen.VoiceAssistant.VoiceInteraction.Dialogs.SpeechAssistant;

/// <summary>
/// Steuert das schrittweise Erfassen, Sammeln und Abschließen eines Feldwerts
/// über die jeweilige Eingabestrategie. Bei vorhandenem Inhalt folgt auf die
/// erste als Stille eingestufte Aufnahme eine Nachfrage, auf die zweite solche
/// Aufnahme in Folge ein Abschluss. Bei leerem Puffer wird die Feldhilfe verstärkt und weiter
/// aufgenommen. Erkennungsfehler zählen gesondert und führen nach begrenzten
/// Wiederholungen zur Rückgabe ohne Wert. Befehle können ein Dialogergebnis
/// liefern oder die Eingabe nach Fokus- oder Moduswechsel beenden.
/// </summary>
internal sealed class CharacterAccumulationWorkflowDriver
{
    private readonly ILogger<CharacterAccumulationWorkflowDriver> _logger;

    public CharacterAccumulationWorkflowDriver(ILogger<CharacterAccumulationWorkflowDriver> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<CharacterAccumulationResult> RunAsync(
        ICharacterAccumulationStrategy strategy,
        CharacterAccumulationContext context,
        string initialTranscript,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(strategy);
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(initialTranscript);

        var currentTranscript = initialTranscript.Trim();

        // Die Wiederholungsgrenze verwendet das modellierte MaxRetries auch für
        // Erkennungsfehler. Mindestens eine Wiederholung bleibt erlaubt, selbst
        // wenn der konfigurierte Wert null ist.
        var recognizerFaultBudget = Math.Max(context.Context.VoiceSettings.GetMaxRetries(), 1);

        while (true)
        {
            var outcome = await strategy.ProcessTurnAsync(context, currentTranscript, cancellationToken)
                .ConfigureAwait(false);
            if (ResolveTurnOutcome(strategy, outcome) is { } terminal)
            {
                return terminal;
            }

            var next = await CaptureNextTranscriptAsync(strategy, context, recognizerFaultBudget, cancellationToken)
                .ConfigureAwait(false);
            if (next.Terminal is { } captureTerminal)
            {
                return captureTerminal;
            }

            currentTranscript = next.Transcript!;
        }
    }

    private static CharacterAccumulationResult? ResolveTurnOutcome(
        ICharacterAccumulationStrategy strategy,
        CharacterAccumulationTurnOutcome outcome)
    {
        // Befehle mit Dialogergebnis oder Fokus-/Moduswechsel verwerfen den bisherigen Puffer.
        if (outcome.DialogResult is { } dialogResult)
        {
            return CharacterAccumulationResult.CommandExecuted(dialogResult);
        }

        if (outcome.ExitedOnFocusOrModeChange)
        {
            return CharacterAccumulationResult.FocusOrModeChanged();
        }

        if (!outcome.Finalized)
        {
            return null;
        }

        // Eine ausdrückliche Übernahme wird für die nachfolgende Feldbestätigung gekennzeichnet.
        var value = strategy.GetFinalizedValue();
        var confidence = strategy.AggregatedConfidencePercent;
        return outcome.FinalizedByExplicitAccept
            ? CharacterAccumulationResult.CapturedByExplicitAccept(value, confidence)
            : CharacterAccumulationResult.Captured(value, confidence);
    }

    private async Task<(string? Transcript, CharacterAccumulationResult? Terminal)> CaptureNextTranscriptAsync(
        ICharacterAccumulationStrategy strategy,
        CharacterAccumulationContext context,
        int recognizerFaultBudget,
        CancellationToken cancellationToken)
    {
        // Jedes gelieferte Transkript beginnt einen neuen Aufnahmezyklus mit eigener Fehlergrenze.
        var recognizerFaults = 0;
        var rePromptedThisSilence = false;
        while (true)
        {
            var capture = await strategy.CaptureNextTurnAsync(context, cancellationToken).ConfigureAwait(false);
            if (capture.Kind == CharacterAccumulationCaptureKind.Transcribed)
            {
                return (capture.Transcript, null);
            }

            // Erkennungsfehler unterbrechen die Nachfragefolge und lösen keine Feldhilfe aus.
            if (capture.Kind == CharacterAccumulationCaptureKind.RecognizerUnavailable)
            {
                if (++recognizerFaults > recognizerFaultBudget)
                {
                    await AnnounceRecognizerUnavailableAsync(strategy, context, cancellationToken).ConfigureAwait(false);
                    return (null, CharacterAccumulationResult.NotCaptured());
                }

                rePromptedThisSilence = false;
                continue;
            }

            if (!strategy.HasContent)
            {
                await context.AutoHelp.RegisterFailureAsync(context.Field.FieldId, cancellationToken)
                    .ConfigureAwait(false);
                continue;
            }

            if (rePromptedThisSilence)
            {
                return (null, CharacterAccumulationResult.Captured(
                    strategy.GetFinalizedValue(),
                    strategy.AggregatedConfidencePercent));
            }

            rePromptedThisSilence = true;
            await strategy.AnnounceContinueOrDoneAsync(context, cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task AnnounceRecognizerUnavailableAsync(
        ICharacterAccumulationStrategy strategy,
        CharacterAccumulationContext context,
        CancellationToken cancellationToken)
    {
        // Der Hinweis kündigt den Neustart ohne den zuvor diktierten Teilwert an.
        try
        {
            await strategy.AnnounceRecognizerUnavailableAsync(context, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                ex,
                "Recognizer-unavailable announcement failed; handing the field back uncaptured anyway.");
        }
    }
}
