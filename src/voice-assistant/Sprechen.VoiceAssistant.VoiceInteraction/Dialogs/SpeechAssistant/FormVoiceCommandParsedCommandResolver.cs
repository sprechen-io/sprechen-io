namespace Sprechen.VoiceAssistant.VoiceInteraction.Dialogs.SpeechAssistant;

/// <summary>
/// Erkennt einen Befehl und bildet daraus ein vorläufiges Ergebnis für
/// die spätere Ausführungsentscheidung. Prüft außerdem, ob ein erkanntes
/// Wiederholungswort als Feldinhalt behandelt werden soll.
/// </summary>
internal sealed class FormVoiceCommandParsedCommandResolver
{
    internal delegate bool TryMapWorkflowCommand<TCommand>(string commandId, out TCommand command);

    /// <summary>
    /// Prüft das isolierte Auftreten eines globalen Befehls erst nach erfolgreicher
    /// Zuordnung zur Aktion des Eingabemodus. Ohne Zuordnung gilt dessen Vorgabe weiter.
    /// </summary>
    internal static bool TryResolveWorkflowCommand<TCommand>(
        FormVoiceCommandContext context,
        string transcript,
        TryMapWorkflowCommand<TCommand> tryMap,
        ref TCommand command,
        ref bool isIsolatedCommandSignal,
        out string? globalCommandId)
    {
        globalCommandId = null;
        if (!FormGlobalCommandParser.TryParse(
                context.Contract,
                transcript,
                context.IsoCode,
                context.VoiceSettings.GetPolitenessLevel(),
                out var matchedCommandId,
                out _)
            || !tryMap(matchedCommandId, out command))
        {
            return false;
        }

        globalCommandId = matchedCommandId;
        isIsolatedCommandSignal = FormGlobalCommandParser.IsIsolatedCommandSignal(
            context.Contract,
            transcript,
            matchedCommandId,
            context.IsoCode,
            context.VoiceSettings.GetPolitenessLevel());
        return true;
    }

    public FormVoiceCommandParsedCommandDraft Resolve(
        FormVoiceCommandContext context,
        FormVoiceCommandTranscriptSourceResolution sourceResolution)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(sourceResolution);

        var politenessLevel = context.VoiceSettings.GetPolitenessLevel();
        var parsedCommandId = string.Empty;
        string? parsedCommandArgument = null;
        var hasParsedCommand = FormGlobalCommandParser.TryParse(
                context.Contract,
                sourceResolution.CommandTranscript,
                context.IsoCode,
                politenessLevel,
                out parsedCommandId,
                out parsedCommandArgument);

        var repeatShouldRemainInput = hasParsedCommand
            && FormVoiceCommandCommandSemantics.ShouldTreatRepeatAsInput(
                context.Contract,
                sourceResolution.Source.TrimmedTranscript,
                parsedCommandId,
                context.IsoCode,
                politenessLevel,
                context.AcceptedCommandAnchorForms);

        return new FormVoiceCommandParsedCommandDraft(
            hasParsedCommand,
            parsedCommandId,
            parsedCommandArgument,
            repeatShouldRemainInput);
    }
}
