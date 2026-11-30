using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.Identifiers;

namespace Sprechen.Mda.Contracts.Tests;

internal static class FormsCatalogPreflightTestData
{
    internal static FormsCatalog CreateValidCatalog() => new()
    {
        SchemaVersion = "1",
        CatalogVersion = "1",
        SelectionDialog = new ApplicationSelectionDialog
        {
            SchemaVersion = "1",
            ModelVersion = "1",
            SelectionDialogId = "default.selectionDialog",
            SupportedLanguages = ["de"],
            DefaultLanguage = "de",
            StrictLocalization = true,
            Prompts =
            [
                new CatalogVoicePrompt
                {
                    PromptId = "app.help",
                    Text = new LocalizedText { ["de"] = "hilfe" }
                },
                new CatalogVoicePrompt
                {
                    PromptId = "catalog.app.confirmation.repeat",
                    Text = new LocalizedText
                    {
                        ["de@formal"] = "Bitte sagen Sie ja oder nein.",
                        ["de@informal"] = "Bitte sag ja oder nein."
                    }
                },
                new CatalogVoicePrompt
                {
                    PromptId = "catalog.form.confirmation.repeat",
                    Text = new LocalizedText
                    {
                        ["de@formal"] = "Bitte sagen Sie ja oder nein.",
                        ["de@informal"] = "Bitte sag ja oder nein."
                    }
                },
                new CatalogVoicePrompt
                {
                    PromptId = "catalog.app.reListen",
                    Text = new LocalizedText
                    {
                        ["de@formal"] = "Verstanden. Ich höre weiter zu.",
                        ["de@informal"] = "Verstanden. Ich höre dir weiter zu.",
                        ["en"] = "Got it. I am still listening."
                    }
                },
                new CatalogVoicePrompt
                {
                    PromptId = "catalog.form.reListen",
                    Text = new LocalizedText
                    {
                        ["de@formal"] = "Verstanden. Ich höre weiter zu.",
                        ["de@informal"] = "Verstanden. Ich höre dir weiter zu.",
                        ["en"] = "Got it. I am still listening."
                    }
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
        },
        Applications =
        [
            new ApplicationDescriptor
            {
                ApplicationId = "app1",
                DisplayName = new LocalizedText { ["de"] = "App 1" },
                Description = new LocalizedText { ["de"] = "Description 1" },
                SupportedLanguages = ["de"],
                DefaultLanguage = "de",
                Tags = ["test", "sample"],
                Forms =
                [
                    CreateGermanFormDescriptor(FormId.From("form1"), "Form 1", "Form Description")
                ]
            }
        ]
    };

    internal static FormsCatalog CreateCatalogWithApplication(ApplicationDescriptor application) => new()
    {
        SchemaVersion = "1",
        CatalogVersion = "1",
        Applications = [application]
    };

    internal static FormDescriptor CreateGermanFormDescriptor(FormId formId, string name, string description) => new()
    {
        FormId = formId,
        DisplayName = new LocalizedText { ["de"] = name },
        Description = new LocalizedText { ["de"] = description },
        LatestContractVersion = "1",
        AvailableContractVersions = ["1"]
    };
}
