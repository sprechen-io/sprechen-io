using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Speech.TestDoubles;

namespace Sprechen.VoiceAssistant.Behavior.Tests.Dialogs.SpeechAssistant;

internal static class SpeechAssistantApplicationSelectionDialogFixture
{
    internal static ApplicationSelectionDialog CreateVersionFiveSelectionDialog(
        string selectionDialogId,
        List<CatalogVoicePrompt> prompts)
        => new()
        {
            SchemaVersion = "1",
            ModelVersion = "5",
            SelectionDialogId = selectionDialogId,
            SupportedLanguages = ["de"],
            DefaultLanguage = "de",
            StrictLocalization = true,
            Prompts = prompts,
            Intents = [.. FormsCatalogIntentTestCatalog.CreateIntents(
                FormsCatalogIntentTestCatalog.IntentVariant.SpeechAssistant)],
            NumberWords = [.. FormsCatalogIntentTestCatalog.CreateNumberWords()]
        };

    internal static CatalogVoicePrompt CreatePrompt(string promptId, string germanText)
        => FormSelectionTestCatalog.CreatePrompt(promptId, ("de", germanText));
}
