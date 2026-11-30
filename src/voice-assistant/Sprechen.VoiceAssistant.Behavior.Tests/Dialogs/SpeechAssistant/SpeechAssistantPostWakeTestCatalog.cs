using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.Identifiers;
using Sprechen.Mda.Contracts.V1.Localization;

namespace Sprechen.VoiceAssistant.Behavior.Tests.Dialogs.SpeechAssistant;

internal static class SpeechAssistantPostWakeTestCatalog
{
    internal const string AppName = "Beispiel";
    internal const string HelpPrompt =
        "Sagen Sie alle Anwendungen, Suche nach, Name, Nummer, wiederholen oder abbrechen.";

    private const string SingleApplicationPrompt =
        "Es gibt eine Anwendung: {{name}}. Sagen Sie den Namen oder Hilfe.";

    internal static FormsCatalog CreatePostWakeCatalog()
        => CreateCatalog(CreatePostWakeSelectionDialog(), CreateApplication("sample.application", bilingual: false));

    internal static FormsCatalog CreateTurnFeedbackCatalog(string cancelledPrompt, string unrecognizedPrompt)
        => CreateCatalog(
            CreateTurnFeedbackSelectionDialog(cancelledPrompt, unrecognizedPrompt),
            CreateApplication("beispiel.app", bilingual: true));

    private static FormsCatalog CreateCatalog(ApplicationSelectionDialog selectionDialog, ApplicationDescriptor application)
        => new()
        {
            SchemaVersion = "1",
            CatalogVersion = "1",
            VoiceDialogSettings = new VoiceDialogSettings { ConfirmationPolicy = ConfirmationPolicy.Never },
            SelectionDialog = selectionDialog,
            Applications = [application]
        };

    private static ApplicationDescriptor CreateApplication(string id, bool bilingual)
    {
        LocalizedText Localize(string german, string english)
        {
            var text = new LocalizedText { ["de"] = german };
            if (bilingual)
            {
                text["en"] = english;
            }

            return text;
        }

        return new ApplicationDescriptor
        {
            ApplicationId = id,
            DisplayName = Localize(AppName, AppName),
            Description = Localize($"{AppName} Beschreibung", $"{AppName} description"),
            SupportedLanguages = bilingual ? ["de", "en"] : ["de"],
            DefaultLanguage = "de",
            Forms =
            [
                new FormDescriptor
                {
                    FormId = FormId.From("main-form"),
                    DisplayName = Localize("Hauptformular", "Main form"),
                    Description = Localize("Hauptformular", "Main form"),
                    LatestContractVersion = "1",
                    AvailableContractVersions = ["1"]
                }
            ]
        };
    }

    private static ApplicationSelectionDialog CreatePostWakeSelectionDialog()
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
                CreatePrompt(CatalogDialogPromptIds.AppAnnouncingSingle, ("de", SingleApplicationPrompt)),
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

    private static ApplicationSelectionDialog CreateTurnFeedbackSelectionDialog(string cancelledPrompt, string unrecognizedPrompt)
    {
        return SpeechAssistantSelectionEndToEndHarness.CreateSelectionDialog(
            new Dictionary<string, string>
            {
                [CatalogDialogPromptIds.AppAnnouncingSingle] = SingleApplicationPrompt,
                [CatalogDialogPromptIds.AppListIntro] = "Verfuegbare Anwendungen: {{count}}.",
                [CatalogDialogPromptIds.AppSearchResultsIntro] = "Gefunden: {{count}} Anwendungen fuer {{query}}.",
                [CatalogDialogPromptIds.AppHelp] = HelpPrompt,
                [CatalogDialogPromptIds.AppCancelled] = cancelledPrompt,
                [CatalogDialogPromptIds.AppChangeLanguage] = "Sagen Sie Sprache wechseln plus eine unterstuetzte Sprache.",
                [CatalogDialogPromptIds.AppNoApplications] = "Keine Anwendungen verfuegbar.",
                [CatalogDialogPromptIds.AppNoSearchResults] = "Keine Anwendungen fuer {{query}} gefunden.",
                [CatalogDialogPromptIds.AppInvalidNumber] = "Bitte waehlen Sie eine Zahl zwischen 1 und {{max}}.",
                [CatalogDialogPromptIds.AppNoDescription] = "Keine Beschreibung verfuegbar.",
            },
            "There is one application: {{name}}. Say the name or help.",
            "Say all applications, search for, name, number, repeat or cancel.",
            SpeechAssistantSelectionEndToEndHarness.CreatePrompt(
                CatalogDialogPromptIds.AppUnrecognized,
                unrecognizedPrompt,
                "I did not understand. Please repeat."));
    }
}
