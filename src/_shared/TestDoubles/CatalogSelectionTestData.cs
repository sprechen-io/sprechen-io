using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.Tests.TestDoubles;

internal static class CatalogSelectionTestData
{
    internal static ApplicationSelectionDialog CreateSelectionDialog()
    {
        return new ApplicationSelectionDialog
        {
            SchemaVersion = "1",
            ModelVersion = "5",
            SelectionDialogId = "sample.catalog.selection",
            SupportedLanguages = ["de"],
            DefaultLanguage = "de",
            StrictLocalization = false,
            Prompts =
            [
                new CatalogVoicePrompt
                {
                    PromptId = "catalog.app.help",
                    Text = new LocalizedText { ["de"] = "Hilfe." }
                },
                new CatalogVoicePrompt
                {
                    PromptId = ApplicationSelectionRequiredPromptId.AppConfirmationRepeat,
                    Text = new LocalizedText { ["de"] = "Bitte sagen Sie ja oder nein." }
                },
                new CatalogVoicePrompt
                {
                    PromptId = ApplicationSelectionRequiredPromptId.FormConfirmationRepeat,
                    Text = new LocalizedText { ["de"] = "Bitte sagen Sie ja oder nein." }
                },
                new CatalogVoicePrompt
                {
                    PromptId = ApplicationSelectionRequiredPromptId.AppReListen,
                    Text = new LocalizedText { ["de"] = "Verstanden. Ich höre weiter zu." }
                },
                new CatalogVoicePrompt
                {
                    PromptId = ApplicationSelectionRequiredPromptId.FormReListen,
                    Text = new LocalizedText { ["de"] = "Verstanden. Ich höre weiter zu." }
                }
            ],
            Intents =
            [
                new CatalogVoiceIntent
                {
                    IntentId = CatalogVoiceIntentId.Help,
                    MatchMode = CatalogVoiceIntentMatchMode.Phrase,
                    Utterances = [new LocalizedText { ["de"] = "hilfe" }]
                }
            ],
            NumberWords =
            [
                new CatalogVoiceNumberWord
                {
                    Value = 1,
                    Utterances = [new LocalizedText { ["de"] = "eins" }]
                }
            ]
        };
    }

    internal static ApplicationSelectionDialogProfile CreateApplicationSelectionDialogProfile()
    {
        return new ApplicationSelectionDialogProfile
        {
            SchemaVersion = "1",
            ProfileVersion = "1",
            ProfileId = "sample.catalog.default",
            MaxRetries = 3
        };
    }
}
