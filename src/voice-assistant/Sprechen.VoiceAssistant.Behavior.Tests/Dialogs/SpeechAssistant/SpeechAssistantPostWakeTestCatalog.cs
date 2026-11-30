using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.Identifiers;
using Sprechen.Mda.Contracts.V1.Localization;

namespace Sprechen.VoiceAssistant.Behavior.Tests.Dialogs.SpeechAssistant;

internal static class SpeechAssistantPostWakeTestCatalog
{
    internal const string HelpPrompt =
        "Sagen Sie alle Anwendungen, Suche nach, Name, Nummer, wiederholen oder abbrechen.";

    internal static FormsCatalog Create(VoiceDialogSettings settings)
    {
        var application = CreateApplication("sample.application", "Beispiel");
        return new FormsCatalog
        {
            SchemaVersion = "1",
            CatalogVersion = "1",
            VoiceDialogSettings = settings,
            SelectionDialog = CreateSelectionDialog(),
            Applications = [application]
        };
    }

    private static ApplicationDescriptor CreateApplication(string id, string displayName)
    {
        return new ApplicationDescriptor
        {
            ApplicationId = id,
            DisplayName = new LocalizedText { ["de"] = displayName },
            Description = new LocalizedText { ["de"] = $"{displayName} Beschreibung" },
            SupportedLanguages = ["de"],
            DefaultLanguage = "de",
            Forms =
            [
                new FormDescriptor
                {
                    FormId = FormId.From("main-form"),
                    DisplayName = new LocalizedText { ["de"] = "Hauptformular" },
                    Description = new LocalizedText { ["de"] = "Hauptformular" },
                    LatestContractVersion = "1",
                    AvailableContractVersions = ["1"]
                }
            ]
        };
    }

    private static ApplicationSelectionDialog CreateSelectionDialog()
    {
        return new ApplicationSelectionDialog
        {
            SchemaVersion = "1",
            ModelVersion = "1",
            SelectionDialogId = "default.selectionDialog",
            SupportedLanguages = ["de"],
            DefaultLanguage = "de",
            StrictLocalization = true,
            Prompts =
            [
                CreatePrompt(CatalogDialogPromptIds.AppAnnouncingSingle, ("de", "Es gibt eine Anwendung: {{name}}. Sagen Sie den Namen oder Hilfe.")),
                CreatePrompt(CatalogDialogPromptIds.AppAnnouncingMultiple, ("de", "Es gibt {{count}} Anwendungen. Ich nenne sie jetzt.")),
                CreatePrompt(CatalogDialogPromptIds.AppListIntro, ("de", "Verfügbare Anwendungen: {{count}}.")),
                CreatePrompt(CatalogDialogPromptIds.AppListItem, ("de", "Nummer {{number}}: {{name}}.")),
                CreatePrompt(CatalogDialogPromptIds.AppListSelectPrompt, ("de", "Sagen Sie die Nummer oder den Namen.")),
                CreatePrompt(CatalogDialogPromptIds.AppSearchResultsIntro, ("de", "Gefunden: {{count}} Anwendungen für {{query}}.")),
                CreatePrompt(CatalogDialogPromptIds.AppSearchResultsItem, ("de", "Nummer {{number}}: {{name}}.")),
                CreatePrompt(CatalogDialogPromptIds.AppConfirmation, ("de", "{{name}}. Ist das richtig?")),
                CreatePrompt(CatalogDialogPromptIds.AppConfirmationRepeat, ("de", "Bitte sagen Sie ja oder nein.")),
                CreatePrompt(CatalogDialogPromptIds.AppLaunch, ("de", "Starte {{name}}.")),
                CreatePrompt(CatalogDialogPromptIds.AppHelp, ("de", HelpPrompt)),
                CreatePrompt(CatalogDialogPromptIds.AppCancelled, ("de", "Anwendungsauswahl abgebrochen.")),
                CreatePrompt(CatalogDialogPromptIds.AppChangeLanguage, ("de", "Sagen Sie Sprache wechseln plus eine unterstützte Sprache.")),
                CreatePrompt(CatalogDialogPromptIds.AppNoInput, ("de", "Ich habe nichts gehört. Bitte sprechen Sie noch einmal.")),
                CreatePrompt(
                    CatalogDialogPromptIds.AppReListen,
                    ("de", "Verstanden. Ich höre weiter zu."),
                    ("en", "Got it. I am still listening.")),
                CreatePrompt(CatalogDialogPromptIds.AppUnrecognized, ("de", "Das habe ich nicht verstanden. Bitte wiederholen Sie oder sagen Sie Hilfe.")),
                CreatePrompt(CatalogDialogPromptIds.AppNoApplications, ("de", "Keine Anwendungen verfügbar.")),
                CreatePrompt(CatalogDialogPromptIds.AppNoSearchResults, ("de", "Keine Anwendungen für {{query}} gefunden.")),
                CreatePrompt(CatalogDialogPromptIds.AppNoMatch, ("de", "{{name}} wurde nicht gefunden.")),
                CreatePrompt(CatalogDialogPromptIds.AppInvalidNumber, ("de", "Bitte wählen Sie eine Zahl zwischen 1 und {{max}}.")),
                CreatePrompt(CatalogDialogPromptIds.AppNoDescription, ("de", "Keine Beschreibung verfügbar."))
            ],
            Intents = [.. SpeechAssistantCatalogIntentHints.CreateIntents()],
            NumberWords = [.. SpeechAssistantCatalogIntentHints.CreateNumberWords()]
        };
    }

    private static CatalogVoicePrompt CreatePrompt(string promptId, params (string LanguageCode, string Text)[] entries)
    {
        var localizedText = new LocalizedText();
        foreach (var (languageCode, text) in entries)
        {
            localizedText[languageCode] = text;
        }

        return new CatalogVoicePrompt
        {
            PromptId = promptId,
            Text = localizedText
        };
    }
}
