namespace Sprechen.VoiceAssistant.VoiceInteraction.Dialogs.SpeechAssistant;

/// <summary>
/// Löst ein Transkript über die globale Formularbefehlsgrammatik auf und ordnet
/// unterstützte Treffer dem Mengenablauf zu. Zusätzlich wird bestimmt, ob der
/// Befehl isoliert vorliegt. Optionsinhalte verarbeitet der aufrufende Eingabeweg.
/// </summary>
internal sealed class SetWorkflowCommandResolver
{
    private readonly SetWorkflowGlobalCommandMapper _globalCommandMapper;

    public SetWorkflowCommandResolver(SetWorkflowGlobalCommandMapper globalCommandMapper)
    {
        _globalCommandMapper = globalCommandMapper ?? throw new ArgumentNullException(nameof(globalCommandMapper));
    }

    public bool TryResolve(
        FormVoiceCommandContext context,
        string transcript,
        out SetWorkflowCommand command,
        out bool isIsolatedCommandSignal)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentException.ThrowIfNullOrWhiteSpace(transcript);

        command = SetWorkflowCommand.None;
        isIsolatedCommandSignal = false;
        return FormVoiceCommandParsedCommandResolver.TryResolveWorkflowCommand(
            context,
            transcript.Trim(),
            _globalCommandMapper.TryMap,
            ref command,
            ref isIsolatedCommandSignal,
            out _);
    }
}
