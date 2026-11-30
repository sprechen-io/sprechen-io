using Sprechen.Mda.Contracts.V1.VoiceCommands;

namespace Sprechen.VoiceAssistant.CommandParsing.Dialogs.SpeechAssistant;

/// <summary>
/// Erschließt den modellierten Befehlskatalog für das Buchstabieren über mehrere Dialogwechsel.
/// </summary>
public static class SpellingWorkflowCommandCatalogResolver
{
    private static readonly Lazy<VoiceCommandCatalog> Catalog = new(() => EmbeddedVoiceCommandCatalog.Load(
        "navigationsmodell/reference-contracts/voice-commands/voice-commands.spelling-workflow.reference.json",
        "voice.spelling.workflow.v1"));

    public static IReadOnlyList<ResolvedGlobalCommandDefinition> ResolveCommands()
        => EmbeddedVoiceCommandCatalog.ProjectWorkflowCommands(Catalog.Value);
}
