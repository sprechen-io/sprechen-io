using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.VoiceAssistant.CommandParsing.Dialogs.SpeechAssistant;

/// <summary>
/// Ordnet lokalisierte Äußerungen zur Ziffernbearbeitung den modellierten Befehlskennungen zu.
/// </summary>
public static class DigitsWorkflowCommandParser
{
    public static bool TryParse(
        string transcript,
        string isoCode,
        PolitenessLevel politenessLevel,
        out string commandId)
        => WorkflowCommandParser.TryParse(
            DigitsWorkflowCommandCatalogResolver.ResolveCommands,
            transcript,
            isoCode,
            politenessLevel,
            out commandId);
}
