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
        SelectionDialog = CreateSelectionDialog(useReListenText: true),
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

    internal static ApplicationSelectionDialog CreateSelectionDialog(bool useReListenText = false) => new()
    {
        SchemaVersion = "1",
        ModelVersion = "1",
        SelectionDialogId = "default.selectionDialog",
        SupportedLanguages = ["de"],
        DefaultLanguage = "de",
        StrictLocalization = true,
        Prompts =
        [
            CreatePrompt("app.help", "hilfe"),
            CreateConfirmationPrompt(ApplicationSelectionRequiredPromptId.AppConfirmationRepeat),
            CreateConfirmationPrompt(ApplicationSelectionRequiredPromptId.FormConfirmationRepeat),
            CreateReListenPrompt(ApplicationSelectionRequiredPromptId.AppReListen, useReListenText),
            CreateReListenPrompt(ApplicationSelectionRequiredPromptId.FormReListen, useReListenText)
        ],
        Intents = [CreateIntent(CatalogVoiceIntentId.Help, CatalogVoiceIntentMatchMode.Phrase, "hilfe")],
        NumberWords = [CreateNumberWord(1, "eins")]
    };

    internal static ApplicationSelectionDialogProfile CreateSelectionDialogProfile(
        string profileId,
        int? acceptThreshold,
        int? confirmThreshold) => new()
    {
        SchemaVersion = "1",
        ProfileVersion = "1",
        ProfileId = profileId,
        SttMinConfidenceToAccept = acceptThreshold,
        SttMinConfidenceToConfirm = confirmThreshold
    };

    internal static CatalogVoiceIntent CreateIntent(string intentId, string matchMode, string utterance) => new()
    {
        IntentId = intentId,
        MatchMode = matchMode,
        Utterances = [new LocalizedText { ["de"] = utterance }]
    };

    internal static CatalogVoiceNumberWord CreateNumberWord(int value, string utterance) => new()
    {
        Value = value,
        Utterances = [new LocalizedText { ["de"] = utterance }]
    };

    internal static CatalogVoicePrompt CreatePrompt(string promptId, string text) => new()
    {
        PromptId = promptId,
        Text = new LocalizedText { ["de"] = text }
    };

    internal static CatalogVoicePrompt CreateConfirmationPrompt(string promptId) => new()
    {
        PromptId = promptId,
        Text = new LocalizedText
        {
            ["de@formal"] = "Bitte sagen Sie ja oder nein.",
            ["de@informal"] = "Bitte sag ja oder nein."
        }
    };

    private static CatalogVoicePrompt CreateReListenPrompt(string promptId, bool useReListenText) =>
        useReListenText
            ? new CatalogVoicePrompt
            {
                PromptId = promptId,
                Text = new LocalizedText
                {
                    ["de@formal"] = "Verstanden. Ich höre weiter zu.",
                    ["de@informal"] = "Verstanden. Ich höre dir weiter zu.",
                    ["en"] = "Got it. I am still listening."
                }
            }
            : CreateConfirmationPrompt(promptId);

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
