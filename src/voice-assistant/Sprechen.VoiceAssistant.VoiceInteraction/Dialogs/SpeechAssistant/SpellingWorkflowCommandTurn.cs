namespace Sprechen.VoiceAssistant.VoiceInteraction.Dialogs.SpeechAssistant;

/// <summary>
/// Löst Buchstabierbefehle auf, verarbeitet begleitende Zeichen vor einem
/// Abschlussbefehl und protokolliert den Abschluss vor der Befehlsausführung.
/// </summary>
internal sealed class SpellingWorkflowCommandTurn
{
    private readonly SpellingWorkflowCommandResolver _resolver;
    private readonly SpellingWorkflowCommandActionFlow _actions;
    private readonly IDialogDecisionSink _decisionSink;

    public SpellingWorkflowCommandTurn(
        SpellingWorkflowCommandResolver resolver,
        SpellingWorkflowCommandActionFlow actions,
        IDialogDecisionSink? decisionSink)
    {
        _resolver = resolver ?? throw new ArgumentNullException(nameof(resolver));
        _actions = actions ?? throw new ArgumentNullException(nameof(actions));
        _decisionSink = decisionSink ?? NullDialogDecisionSink.Instance;
    }

    public async Task<CharacterAccumulationTurnOutcome?> TryExecuteAsync(
        CharacterAccumulationContext context,
        string transcript,
        SpellingWorkflowBuffer buffer,
        SpellingBlockReadback blockReadback,
        Action<string> accumulateBeforeFinalize,
        CancellationToken cancellationToken)
    {
        if (!_resolver.TryResolve(
                context.Context,
                transcript,
                out var command,
                out var isIsolatedCommandSignal,
                out var globalCommandId))
        {
            return null;
        }

        if (command == SpellingWorkflowCommand.Complete)
        {
            // Nur den Text vor dem Abschlusswort als Buchstaben verarbeiten.
            if (!isIsolatedCommandSignal
                && globalCommandId is { } finalizeCommandId
                && CharacterAccumulationFinalizeSuffix.TryStrip(context, transcript, finalizeCommandId, out var remainder))
            {
                accumulateBeforeFinalize(remainder);
            }

            await _decisionSink
                .RecordAsync(
                    DialogDecisions.SpellingTerminator(
                        globalCommandId ?? "local",
                        isIsolatedCommandSignal,
                        transcript.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length),
                    cancellationToken)
                .ConfigureAwait(false);
            await _decisionSink
                .RecordAsync(
                    DialogDecisions.SpellingBuffer(buffer.GetValue().Length, buffer.BlockCount),
                    cancellationToken)
                .ConfigureAwait(false);
        }

        return await _actions.HandleAsync(
                command,
                buffer,
                blockReadback,
                context.Context,
                context.Field,
                context.Session,
                cancellationToken)
            .ConfigureAwait(false);
    }
}
