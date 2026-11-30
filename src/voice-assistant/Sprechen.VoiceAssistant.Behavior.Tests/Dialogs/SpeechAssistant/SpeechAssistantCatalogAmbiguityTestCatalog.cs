using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.Identifiers;

namespace Sprechen.VoiceAssistant.Behavior.Tests.Dialogs.SpeechAssistant;

internal static class SpeechAssistantCatalogAmbiguityTestCatalog
{
    private const string AmbiguityShortTemplate = "Ich habe {{count}} passende Anwendungen gefunden.";
    private const string AmbiguityRefineOrListTemplate = "Ich habe {{count}} passende Anwendungen gefunden. Nennen Sie einen genaueren Teil des Namens, sagen Sie „alle Anwendungen“ für die vollständige Liste oder „abbrechen“.";
    private const string ListIntroTemplate = "Verfügbare Anwendungen: {{count}}.";
    private const string ListItemTemplate = "Nummer {{number}}: {{name}}.";
    internal const string ListSelectPrompt = "Sagen Sie die Nummer oder den Namen.";
    private const string ConfirmationTemplate = "{{name}}. Ist das richtig?";
    private const string LaunchTemplate = "Starte {{name}}.";

    internal static FormsCatalog CreateCatalog(
        ConfirmationPolicy confirmationPolicy,
        params ApplicationDescriptor[] applications)
        => SpeechAssistantApplicationCatalogBuilder.CreateCatalog(
            new VoiceDialogSettings
            {
                ConfirmationPolicy = confirmationPolicy,
                PauseBetweenItemsMs = 0
            },
            CreateSelectionDialog(),
            applications);

    internal static FormsCatalog CreateTravelCatalog(ConfirmationPolicy confirmationPolicy)
        => CreateCatalog(
            confirmationPolicy,
            CreateApplication("reise-alpha", "Reise Alpha"),
            CreateApplication("reise-beta", "Reise Beta"),
            CreateApplication("reise-gamma", "Reise Gamma"),
            CreateApplication("werkzeuge", "Werkzeuge"));

    internal static ApplicationDescriptor CreateApplication(string id, string displayName)
        => CreateApplicationWithForms(id, displayName, ("main-form", "Hauptformular"));

    internal static ApplicationDescriptor CreateApplicationWithForms(
        string id,
        string displayName,
        params (string FormId, string DisplayName)[] forms)
    {
        return new ApplicationDescriptor
        {
            ApplicationId = id,
            DisplayName = new LocalizedText { ["de"] = displayName },
            Description = new LocalizedText { ["de"] = $"Beschreibung für {displayName}" },
            SupportedLanguages = ["de"],
            DefaultLanguage = "de",
            Forms = forms
                .Select((form, index) => new FormDescriptor
                {
                    FormId = FormId.From(form.FormId),
                    DisplayName = new LocalizedText { ["de"] = form.DisplayName },
                    Description = new LocalizedText { ["de"] = $"Beschreibung für {form.DisplayName}" },
                    LatestContractVersion = "1",
                    AvailableContractVersions = ["1"],
                    Sequence = index + 1
                })
                .ToList()
        };
    }

    private static ApplicationSelectionDialog CreateSelectionDialog()
    {
        return new ApplicationSelectionDialog
        {
            SchemaVersion = "1",
            ModelVersion = "5",
            SelectionDialogId = "catalog-ambiguity.behavior-test",
            SupportedLanguages = ["de"],
            DefaultLanguage = "de",
            StrictLocalization = true,
            Prompts =
            [
                CreatePrompt(CatalogDialogPromptIds.AppAnnouncingSingle, "Es gibt eine Anwendung: {{name}}."),
                CreatePrompt(CatalogDialogPromptIds.AppAnnouncingMultiple, "Es gibt {{count}} Anwendungen."),
                CreatePrompt(CatalogDialogPromptIds.AppAmbiguityShortIntro, AmbiguityShortTemplate),
                CreatePrompt(CatalogDialogPromptIds.AppAmbiguityRefineOrList, AmbiguityRefineOrListTemplate),
                CreatePrompt(CatalogDialogPromptIds.AppListIntro, ListIntroTemplate),
                CreatePrompt(CatalogDialogPromptIds.AppListItem, ListItemTemplate),
                CreatePrompt(CatalogDialogPromptIds.AppListSelectPrompt, ListSelectPrompt),
                CreatePrompt(CatalogDialogPromptIds.AppSearchResultsIntro, "Gefunden: {{count}} Anwendungen für {{query}}."),
                CreatePrompt(CatalogDialogPromptIds.AppSearchResultsItem, ListItemTemplate),
                CreatePrompt(CatalogDialogPromptIds.AppConfirmation, ConfirmationTemplate),
                CreatePrompt(CatalogDialogPromptIds.AppLowConfidenceConfirm, "Ich habe {{name}} verstanden. Ist das richtig?"),
                CreatePrompt(CatalogDialogPromptIds.AppExplicitAuthorization, "{{name}} ist noch nicht bestätigt. Sagen Sie Nummer {{number}}."),
                CreatePrompt(CatalogDialogPromptIds.AppVerificationUnavailable, "Die Bestätigung für {{name}} konnte nicht geprüft werden."),
                CreatePrompt(CatalogDialogPromptIds.AppNotOpenedReselect, "{{name}} wurde nicht geöffnet. Wählen Sie erneut."),
                CreatePrompt(CatalogDialogPromptIds.AppConfirmationRepeat, "Bitte sagen Sie ja oder nein."),
                CreatePrompt(CatalogDialogPromptIds.AppLaunch, LaunchTemplate),
                CreatePrompt(CatalogDialogPromptIds.AppHelp, "Sagen Sie Nummer, Name, alle Anwendungen oder abbrechen."),
                CreatePrompt(CatalogDialogPromptIds.AppCancelled, "Anwendungsauswahl abgebrochen."),
                CreatePrompt(CatalogDialogPromptIds.AppChangeLanguage, "Sagen Sie Sprache wechseln plus Zielsprache."),
                CreatePrompt(CatalogDialogPromptIds.AppUnrecognized, "Das habe ich nicht verstanden. Bitte wiederholen Sie."),
                CreatePrompt(CatalogDialogPromptIds.AppNoInput, "Ich habe nichts gehört. Bitte sprechen Sie noch einmal."),
                CreatePrompt(CatalogDialogPromptIds.AppReListen, "Verstanden. Ich höre weiter zu."),
                CreatePrompt(CatalogDialogPromptIds.AppNoApplications, "Keine Anwendungen verfügbar."),
                CreatePrompt(CatalogDialogPromptIds.AppNoSearchResults, "Keine Anwendungen für {{query}} gefunden."),
                CreatePrompt(CatalogDialogPromptIds.AppNoMatch, "{{name}} wurde nicht gefunden."),
                CreatePrompt(CatalogDialogPromptIds.AppInvalidNumber, "Bitte wählen Sie eine Zahl zwischen 1 und {{max}}."),
                CreatePrompt(CatalogDialogPromptIds.AppNoDescription, "Keine Beschreibung verfügbar."),
                CreatePrompt(CatalogDialogPromptIds.FormAnnouncing, "Diese Anwendung hat {{count}} Formulare. Sagen Sie alle Formulare für eine Liste."),
                CreatePrompt(CatalogDialogPromptIds.FormAmbiguityShortIntro, "Ich habe {{count}} passende Formulare gefunden."),
                CreatePrompt(CatalogDialogPromptIds.FormAmbiguityRefineOrList, "Ich habe {{count}} passende Formulare gefunden. Nennen Sie einen genaueren Teil des Namens, sagen Sie „alle Formulare“ für die vollständige Liste oder „abbrechen“."),
                CreatePrompt(CatalogDialogPromptIds.FormSingle, "Starte Formular {{name}}."),
                CreatePrompt(CatalogDialogPromptIds.FormListIntro, "Verfügbare Formulare: {{count}}."),
                CreatePrompt(CatalogDialogPromptIds.FormListItem, "Nummer {{number}}: {{name}}."),
                CreatePrompt(CatalogDialogPromptIds.FormListSelectPrompt, "Sagen Sie die Nummer, den Namen oder „abbrechen“."),
                CreatePrompt(CatalogDialogPromptIds.FormConfirmation, "{{name}}. Ist das richtig?"),
                CreatePrompt(CatalogDialogPromptIds.FormLowConfidenceConfirm, "Ich habe {{name}} verstanden. Ist das richtig?"),
                CreatePrompt(CatalogDialogPromptIds.FormConfirmationRepeat, "Bitte sagen Sie ja oder nein."),
                CreatePrompt(CatalogDialogPromptIds.FormExplicitAuthorization, "{{name}} ist noch nicht bestätigt. Sagen Sie Nummer {{number}}."),
                CreatePrompt(CatalogDialogPromptIds.FormVerificationUnavailable, "Die Bestätigung für {{name}} konnte nicht geprüft werden."),
                CreatePrompt(CatalogDialogPromptIds.FormNotOpenedReselect, "Das Formular {{name}} wurde nicht geöffnet. Wählen Sie erneut."),
                CreatePrompt(CatalogDialogPromptIds.FormLaunch, "Starte {{name}}."),
                CreatePrompt(CatalogDialogPromptIds.FormPrerequisitesNotMet, "Das Formular {{name}} benötigt zuerst {{missingPrerequisites}}."),
                CreatePrompt(CatalogDialogPromptIds.FormHelp, "Sagen Sie alle Formulare, Name, Nummer, wiederholen oder abbrechen."),
                CreatePrompt(CatalogDialogPromptIds.FormCancelled, "Formularauswahl abgebrochen."),
                CreatePrompt(CatalogDialogPromptIds.FormUnrecognized, "Das habe ich nicht verstanden. Bitte wiederholen Sie oder sagen Sie Hilfe."),
                CreatePrompt(CatalogDialogPromptIds.FormNoInput, "Ich habe nichts gehört. Bitte sprechen Sie noch einmal."),
                CreatePrompt(CatalogDialogPromptIds.FormReListen, "Verstanden. Ich höre weiter zu."),
                CreatePrompt(CatalogDialogPromptIds.FormNoForms, "Diese Anwendung hat keine Formulare."),
                CreatePrompt(CatalogDialogPromptIds.FormNoMatch, "{{name}} wurde nicht gefunden."),
                CreatePrompt(CatalogDialogPromptIds.FormInvalidNumber, "Bitte wählen Sie eine Zahl zwischen 1 und {{max}}.")
            ],
            Intents = [.. SpeechAssistantCatalogIntentHints.CreateIntents()],
            NumberWords = [.. SpeechAssistantCatalogIntentHints.CreateNumberWords()]
        };
    }

    private static CatalogVoicePrompt CreatePrompt(string promptId, string text)
    {
        return new CatalogVoicePrompt
        {
            PromptId = promptId,
            Text = new LocalizedText { ["de"] = text }
        };
    }
}
