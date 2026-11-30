namespace Sprechen.VoiceAssistant.VoiceInteraction.Dialogs.SpeechAssistant;

/// <summary>
/// Verarbeitet Buchstabiereingaben über den gemeinsamen
/// <see cref="CharacterAccumulationWorkflowDriver"/>. Der Puffer hält
/// eingegebene Blöcke mit ihren Konfidenzen. Eigene Dienste behandeln
/// Befehle, abgelehnte Eingaben und die datenschutzabhängige Wiedergabe.
/// Jeder Feldzug erhält eine neue Strategie mit eigenem Puffer.
/// </summary>
internal sealed class SpellingAccumulationStrategy : ICharacterAccumulationStrategy
{
    private readonly SpellingWorkflowCommandTurn _commands;
    private readonly IFormTranscriptParser _transcriptParser;
    private readonly SpellingWorkflowSpeech _speech;
    private readonly SpellingWorkflowInputRejectionFlow _inputRejectionFlow;
    private readonly SpellingBlockReadback _blockReadback;
    private readonly SpellingWorkflowBuffer _buffer = new();

    // Konfidenz zunächst zurückhalten und erst mit einem neuen Buchstabierblock
    // speichern. Reine Befehle und abgelehnte Eingaben zählen nicht mit.
    // Beim Löschen eines Blocks entfällt auch dessen Konfidenz aus dem Minimum.
    private int? _pendingTurnConfidencePercent;

    public SpellingAccumulationStrategy(
        SpellingWorkflowCommandTurn commands,
        IFormTranscriptParser transcriptParser,
        SpellingWorkflowSpeech speech,
        SpellingWorkflowInputRejectionFlow inputRejectionFlow,
        SpellingBlockReadback blockReadback,
        int? initialConfidencePercent)
    {
        _commands = commands ?? throw new ArgumentNullException(nameof(commands));
        _transcriptParser = transcriptParser ?? throw new ArgumentNullException(nameof(transcriptParser));
        _speech = speech ?? throw new ArgumentNullException(nameof(speech));
        _inputRejectionFlow = inputRejectionFlow ?? throw new ArgumentNullException(nameof(inputRejectionFlow));
        _blockReadback = blockReadback ?? throw new ArgumentNullException(nameof(blockReadback));
        _pendingTurnConfidencePercent = initialConfidencePercent;
    }

    public bool HasContent => _buffer.HasCharacters;

    // Niedrigste gemeldete Konfidenz der noch vorhandenen Blöcke.
    // Ohne gemeldete Konfidenz bleibt sie unbekannt.
    public int? AggregatedConfidencePercent => _buffer.GetSurvivingMinimumConfidencePercent();

    public string GetFinalizedValue() => _buffer.GetValue();

    private bool TryAppendSpelling(string isoCode, string transcript)
    {
        var parseOutcome = _transcriptParser.ParseSpelling(isoCode, transcript);
        if (!parseOutcome.Success || string.IsNullOrWhiteSpace(parseOutcome.CanonicalValue))
        {
            return false;
        }

        _buffer.Append(parseOutcome.CanonicalValue, _pendingTurnConfidencePercent);
        _pendingTurnConfidencePercent = null;
        return true;
    }

    public async Task<CharacterAccumulationTurnOutcome> ProcessTurnAsync(
        CharacterAccumulationContext context,
        string transcript,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var preparedTurn = await context.AnchoredCommands
            .PrepareTurnAsync(context, transcript, cancellationToken)
            .ConfigureAwait(false);
        if (preparedTurn is not { } turn)
        {
            return CharacterAccumulationTurnOutcome.AwaitNextTurn();
        }

        var (sourceResolution, commandTranscript) = turn;

        var commandOutcome = await _commands
            .TryExecuteAsync(
                context,
                commandTranscript,
                _buffer,
                _blockReadback,
                remainder => TryAppendSpelling(context.Context.IsoCode, remainder),
                cancellationToken)
            .ConfigureAwait(false);
        if (commandOutcome is { } executedCommand)
        {
            return executedCommand;
        }

        // Mit Aktivierungswort eingeleiteten Text als globalen Befehl behandeln.
        // Bei fehlgeschlagener Zuordnung eine Rückmeldung anfordern und keine Buchstaben ergänzen.
        if (sourceResolution.Source.HasExplicitCommandPrefix)
        {
            var anchoredOutcome = await context.AnchoredCommands
                .TryExecuteAsync(context, sourceResolution, cancellationToken)
                .ConfigureAwait(false);
            if (anchoredOutcome is { } outcome)
            {
                return outcome;
            }
        }
        else if (TryAppendSpelling(context.Context.IsoCode, transcript))
        {
            context.AutoHelp.Reset();
            context.Escalation.Reset();
            await _blockReadback
                .ReadBackBlockAsync(context.Context, context.Field, _buffer.GetLastBlock(), cancellationToken)
                .ConfigureAwait(false);
            await _speech.AnnounceAcceptedBlockAsync(context.Context, cancellationToken).ConfigureAwait(false);
            return CharacterAccumulationTurnOutcome.AwaitNextTurn();
        }

        await _inputRejectionFlow.HandleAsync(
                context.Context,
                context.Field,
                context.Session,
                context.StateTracker,
                context.Escalation,
                transcript,
                cancellationToken)
            .ConfigureAwait(false);
        return CharacterAccumulationTurnOutcome.AwaitNextTurn();
    }

    public async Task<CharacterAccumulationTurnCapture> CaptureNextTurnAsync(
        CharacterAccumulationContext context,
        CancellationToken cancellationToken)
    {
        _pendingTurnConfidencePercent = null;
        try
        {
            var captureResult = await _speech.CaptureAsync(context, _buffer, cancellationToken).ConfigureAwait(false);

            // Konfidenz erst zusammen mit einem neu hinzugefügten Block speichern.
            _pendingTurnConfidencePercent = captureResult.SttConfidencePercent;
            if (!string.IsNullOrWhiteSpace(captureResult.FailureCode))
            {
                // Einen Fehlercode im Ergebnis als Erkennungsstörung behandeln,
                // damit fehlender Text nicht den Abschluss nach Stille auslöst.
                return CharacterAccumulationTurnCapture.RecognizerUnavailable;
            }

            return string.IsNullOrWhiteSpace(captureResult.Transcript)
                ? CharacterAccumulationTurnCapture.Silence
                : CharacterAccumulationTurnCapture.Transcribed(captureResult.Transcript);
        }
        catch (NoSpeechDetectedException)
        {
            return CharacterAccumulationTurnCapture.Silence;
        }
        catch (Exception ex) when (RecoverableCaptureFault.IsTransientCaptureFault(ex))
        {
            // Behebbare Erfassungsfehler dem gemeinsamen Treiber melden. Sie dürfen
            // nicht als Stille gelten, die den Abschluss eines vorhandenen Puffers auslösen kann.
            return CharacterAccumulationTurnCapture.RecognizerUnavailable;
        }
    }

    public Task AnnounceContinueOrDoneAsync(
        CharacterAccumulationContext context,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        return _speech.AnnounceContinueOrDoneAsync(context.Context, cancellationToken);
    }

    public Task AnnounceRecognizerUnavailableAsync(
        CharacterAccumulationContext context,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        return _speech.AnnounceRecognizerUnavailableAsync(context.Context, cancellationToken);
    }
}
