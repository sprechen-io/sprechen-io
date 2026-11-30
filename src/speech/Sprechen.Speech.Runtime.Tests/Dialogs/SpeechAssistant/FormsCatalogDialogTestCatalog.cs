using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class FormsCatalogDialogTestCatalog
{
    internal static FormsCatalog CreateAlphaBetaCatalog(VoiceDialogSettings settings, string[]? supportedLanguages = null)
    {
        supportedLanguages ??= ["de"];
        return CreateCatalog(
            settings,
            CreateApplication("alpha", "Alpha", supportedLanguages),
            CreateApplication("beta", "Beta", supportedLanguages));
    }

    internal static FormsCatalog CreateAlphaBetaCaptureFailureCatalog(string[]? supportedLanguages = null)
        => CreateAlphaBetaCatalog(
            new VoiceDialogSettings
            {
                ConfirmationPolicy = ConfirmationPolicy.Never,
                MaxRetries = 0
            },
            supportedLanguages);

    internal static FormsCatalog CreateCatalog(VoiceDialogSettings? settings, params ApplicationDescriptor[] applications)
    {
        return new FormsCatalog
        {
            SchemaVersion = "1",
            CatalogVersion = "1",
            VoiceDialogSettings = settings,
            SelectionDialog = CreateSelectionDialog(),
            Applications = applications.ToList()
        };
    }

    internal static ApplicationDescriptor CreateApplication(
        string id,
        string displayName,
        string[] supportedLanguages,
        string[]? tags = null)
    {
        return new ApplicationDescriptor
        {
            ApplicationId = id,
            DisplayName = new LocalizedText { ["de"] = displayName },
            Description = new LocalizedText { ["de"] = displayName },
            SupportedLanguages = supportedLanguages.ToList(),
            DefaultLanguage = supportedLanguages[0],
            Tags = tags?.ToList(),
            Forms = [CreateForm()]
        };
    }

    // Lokalisierte Namen in allen fünf Sprachen erlauben die Auswahl derselben Anwendung in jeder Testsprache.
    internal static ApplicationDescriptor CreateExampleApplication(
        string id,
        (string De, string En, string Fr, string Es, string It) names)
    {
        var displayName = new LocalizedText
        {
            ["de"] = names.De,
            ["en"] = names.En,
            ["fr"] = names.Fr,
            ["es"] = names.Es,
            ["it"] = names.It
        };

        return new ApplicationDescriptor
        {
            ApplicationId = id,
            DisplayName = displayName,
            Description = displayName,
            SupportedLanguages = ["de", "en", "fr", "es", "it"],
            DefaultLanguage = "de",
            Forms = [CreateForm()]
        };
    }

    private static FormDescriptor CreateForm()
        => new()
        {
            FormId = FormId.From("form-1"),
            DisplayName = new LocalizedText { ["de"] = "Form 1" },
            Description = new LocalizedText { ["de"] = "Form 1" },
            LatestContractVersion = "1",
            AvailableContractVersions = ["1"]
        };

    private static ApplicationSelectionDialog CreateSelectionDialog()
    {
        var sharedSelectionDialog = FormsCatalogIntentTestCatalog.Create().SelectionDialog;
        return new ApplicationSelectionDialog
        {
            SchemaVersion = "1",
            ModelVersion = "1",
            SelectionDialogId = "default.selectionDialog",
            SupportedLanguages = ["de", "en", "fr", "es", "it"],
            DefaultLanguage = "de",
            StrictLocalization = true,
            Prompts =
            [
                CreatePrompt(
                    CatalogDialogPromptIds.AppAnnouncingSingle,
                    ("de", "Es gibt eine Anwendung: {{name}}."),
                    ("en", "There is one application: {{name}}.")),
                CreatePrompt(
                    CatalogDialogPromptIds.AppAnnouncingMultiple,
                    ("de@formal", "Es gibt {{count}} Anwendungen. Ich nenne sie jetzt."),
                    ("de@informal", "Es gibt {{count}} Anwendungen. Ich nenne sie jetzt."),
                    ("en", "There are {{count}} applications. Here they are."),
                    ("fr", "Il y a {{count}} applications. Les voici."),
                    ("es", "Hay {{count}} aplicaciones. Aqui estan."),
                    ("it", "Ci sono {{count}} applicazioni. Eccole.")),
                CreatePrompt(
                    CatalogDialogPromptIds.AppListIntro,
                    ("de", "Verfügbare Anwendungen: {{count}}."),
                    ("en", "Available applications: {{count}}.")),
                CreatePrompt(
                    CatalogDialogPromptIds.AppListItem,
                    ("de", "Nummer {{number}}: {{name}}."),
                    ("en", "Number {{number}}: {{name}}."),
                    ("fr", "Numero {{number}} : {{name}}."),
                    ("es", "Numero {{number}}: {{name}}."),
                    ("it", "Numero {{number}}: {{name}}.")),
                CreatePrompt(
                    CatalogDialogPromptIds.AppListSelectPrompt,
                    ("de", "Sagen Sie die Nummer oder den Namen."),
                    ("de@informal", "Sag die Nummer oder den Namen."),
                    ("en", "Say the number or name."),
                    ("fr", "Dites le numero ou le nom."),
                    ("es", "Diga el numero o el nombre."),
                    ("it", "Dica il numero o il nome.")),
                CreatePrompt(
                    CatalogDialogPromptIds.AppSearchResultsIntro,
                    ("de", "Gefunden: {{count}} Anwendungen für {{query}}."),
                    ("en", "Found {{count}} applications for {{query}}.")),
                CreatePrompt(
                    CatalogDialogPromptIds.AppSearchResultsItem,
                    ("de", "Nummer {{number}}: {{name}}."),
                    ("en", "Number {{number}}: {{name}}.")),
                CreatePrompt(
                    CatalogDialogPromptIds.AppConfirmation,
                    ("de", "{{name}}. Ist das richtig?"),
                    ("en", "{{name}}. Is that correct?"),
                    ("fr", "{{name}}. Est-ce correct ?"),
                    ("es", "{{name}}. Es correcto?"),
                    ("it", "{{name}}. E corretto?")),
                CreatePrompt(
                    CatalogDialogPromptIds.AppLowConfidenceConfirm,
                    ("de", "Ich bin unsicher. Meinten Sie {{name}}?"),
                    ("de@informal", "Ich bin unsicher. Meintest du {{name}}?"),
                    ("en", "I am unsure. Did you mean {{name}}?"),
                    ("fr", "Je ne suis pas sur. Vouliez-vous dire {{name}} ?"),
                    ("es", "No estoy seguro. Queria decir {{name}}?"),
                    ("it", "Non sono sicuro. Intendevi {{name}}?")),
                CreatePrompt(
                    CatalogDialogPromptIds.AppConfirmationRepeat,
                    ("de", "Bitte sagen Sie ja oder nein."),
                    ("de@informal", "Bitte sag ja oder nein."),
                    ("en", "Please say yes or no.")),
                CreatePrompt(
                    CatalogDialogPromptIds.AppLaunch,
                    ("de", "Starte {{name}}."),
                    ("en", "Starting {{name}}."),
                    ("fr", "Demarrage de {{name}}."),
                    ("es", "Iniciando {{name}}."),
                    ("it", "Avvio di {{name}}.")),
                CreatePrompt(
                    CatalogDialogPromptIds.AppHelp,
                    ("de@formal", "Sagen Sie alle Anwendungen, Suche nach, Nummer, wiederholen oder abbrechen."),
                    ("de@informal", "Sag alle Anwendungen, Suche nach, Nummer, wiederholen oder abbrechen."),
                    ("en", "Say all applications, search for, number, repeat or cancel.")),
                CreatePrompt(
                    CatalogDialogPromptIds.AppCancelled,
                    ("de", "Anwendungsauswahl abgebrochen."),
                    ("en", "Application selection cancelled.")),
                CreatePrompt(
                    CatalogDialogPromptIds.AppChangeLanguage,
                    ("de", "Sagen Sie Sprache wechseln plus eine unterstützte Sprache."),
                    ("de@informal", "Sag Sprache wechseln plus eine unterstützte Sprache."),
                    ("en", "Say change language plus a supported language.")),
                CreatePrompt(
                    CatalogDialogPromptIds.AppUnrecognized,
                    ("de", "Das habe ich nicht verstanden. Bitte wiederholen Sie oder sagen Sie Hilfe."),
                    ("de@informal", "Das habe ich nicht verstanden. Bitte wiederhole oder sag Hilfe."),
                    ("en", "I did not understand that. Please repeat or say help.")),
                CreatePrompt(
                    CatalogDialogPromptIds.AppNoInput,
                    ("de@formal", "Ich habe nichts gehört. Bitte sprechen Sie noch einmal."),
                    ("de@informal", "Ich habe nichts gehört. Bitte sprich noch einmal."),
                    ("en", "I didn't hear anything. Please speak again.")),
                CreatePrompt(
                    CatalogDialogPromptIds.AppReListen,
                    ("de", "Verstanden. Ich höre weiter zu."),
                    ("en", "Got it. I am still listening.")),
                CreatePrompt(
                    CatalogDialogPromptIds.AppCaptureFailedTerminal,
                    ("de", "Aufnahmefehler. Die Anwendungsauswahl wird beendet."),
                    ("en", "Capture failed. Ending application selection.")),
                CreatePrompt(
                    CatalogDialogPromptIds.AppNoApplications,
                    ("de", "Keine Anwendungen verfügbar."),
                    ("en", "No applications are available.")),
                CreatePrompt(
                    CatalogDialogPromptIds.AppNoSearchResults,
                    ("de", "Keine Anwendungen für {{query}} gefunden."),
                    ("en", "No applications found for {{query}}.")),
                CreatePrompt(
                    CatalogDialogPromptIds.AppNoMatch,
                    ("de", "{{name}} wurde nicht gefunden."),
                    ("en", "{{name}} was not found.")),
                CreatePrompt(
                    CatalogDialogPromptIds.AppInvalidNumber,
                    ("de", "Bitte wählen Sie eine Zahl zwischen 1 und {{max}}."),
                    ("de@informal", "Bitte wähle eine Zahl zwischen 1 und {{max}}."),
                    ("en", "Please choose a number between 1 and {{max}}.")),
                CreatePrompt(
                    CatalogDialogPromptIds.AppNoDescription,
                    ("de", "Keine Beschreibung verfügbar."),
                    ("en", "No description available."))
            ],
            Intents = [.. sharedSelectionDialog.Intents],
            NumberWords = [.. sharedSelectionDialog.NumberWords]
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
