using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.VoiceAssistant.CommandParsing.Dialogs.SpeechAssistant;

/// <summary>
/// Ordnet lokalisierte Äußerungen beim Buchstabieren den modellierten Befehlskennungen zu.
/// </summary>
public static class SpellingWorkflowCommandParser
{
    public static bool TryParse(
        string transcript,
        string isoCode,
        PolitenessLevel politenessLevel,
        out string commandId)
        => WorkflowCommandParser.TryParse(
            SpellingWorkflowCommandCatalogResolver.ResolveCommands,
            transcript,
            isoCode,
            politenessLevel,
            out commandId);
}
