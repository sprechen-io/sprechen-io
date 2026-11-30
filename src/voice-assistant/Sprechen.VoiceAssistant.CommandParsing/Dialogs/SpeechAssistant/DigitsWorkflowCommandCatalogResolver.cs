using Sprechen.Mda.Contracts.V1.VoiceCommands;

namespace Sprechen.VoiceAssistant.CommandParsing.Dialogs.SpeechAssistant;

/// <summary>
/// Erschließt den modellierten Befehlskatalog für die Bearbeitung diktierter Ziffern.
/// </summary>
public static class DigitsWorkflowCommandCatalogResolver
{
    private static readonly Lazy<VoiceCommandCatalog> Catalog = new(() => EmbeddedVoiceCommandCatalog.Load(
        "navigationsmodell/reference-contracts/voice-commands/voice-commands.digits-workflow.reference.json",
        "voice.digits.workflow.v1"));

    public static IReadOnlyList<ResolvedGlobalCommandDefinition> ResolveCommands()
        => EmbeddedVoiceCommandCatalog.ProjectWorkflowCommands(Catalog.Value);
}
