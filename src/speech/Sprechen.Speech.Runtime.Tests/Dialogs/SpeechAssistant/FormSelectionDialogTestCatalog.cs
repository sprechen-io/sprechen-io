using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class FormSelectionDialogTestCatalog
{
    internal static FormsCatalog Create(VoiceDialogSettings? settings = null, ApplicationDescriptor? application = null)
    {
        return new FormsCatalog
        {
            SchemaVersion = "1",
            CatalogVersion = "1",
            VoiceDialogSettings = settings ?? new VoiceDialogSettings { ConfirmationPolicy = ConfirmationPolicy.Never },
            SelectionDialog = CreateSelectionDialog(),
            Applications = [application ?? CreateApplication(("a", "Alpha"), ("b", "Beta"))]
        };
    }

    internal static ApplicationDescriptor CreateApplication(params (string Id, string DisplayName)[] forms)
    {
        return new ApplicationDescriptor
        {
            ApplicationId = "multi",
            DisplayName = new LocalizedText { ["de"] = "multi" },
            Description = new LocalizedText { ["de"] = "multi" },
            SupportedLanguages = ["de"],
            DefaultLanguage = "de",
            Forms = forms
                .Select(form => new FormDescriptor
                {
                    FormId = FormId.From(form.Id),
                    DisplayName = new LocalizedText { ["de"] = form.DisplayName },
                    Description = new LocalizedText { ["de"] = form.DisplayName },
                    LatestContractVersion = "1",
                    AvailableContractVersions = ["1"]
                })
                .ToList()
        };
    }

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
                    CatalogDialogPromptIds.FormAnnouncing,
                    ("de@formal", "Diese Anwendung hat {{count}} Formulare. Sagen Sie 'alle Formulare' für eine Liste."),
                    ("de@informal", "Diese Anwendung hat {{count}} Formulare. Sag 'alle Formulare' für eine Liste."),
                    ("en", "This application has {{count}} forms. Say 'all forms' for a list.")),
                CreatePrompt(
                    CatalogDialogPromptIds.FormSingle,
                    ("de", "Starte Formular {{name}}."),
                    ("en", "Starting form {{name}}.")),
                CreatePrompt(
                    CatalogDialogPromptIds.FormListIntro,
                    ("de", "Verfügbare Formulare: {{count}}."),
                    ("en", "Available forms: {{count}}.")),
                CreatePrompt(
                    CatalogDialogPromptIds.FormListItem,
                    ("de", "Nummer {{number}}: {{name}}."),
                    ("en", "Number {{number}}: {{name}}.")),
                CreatePrompt(
                    CatalogDialogPromptIds.FormListSelectPrompt,
                    ("de", "Sagen Sie die Nummer oder den Namen."),
                    ("de@informal", "Sag die Nummer oder den Namen."),
                    ("en", "Say the number or name.")),
                CreatePrompt(
                    CatalogDialogPromptIds.FormConfirmation,
                    ("de", "{{name}}. Ist das richtig?"),
                    ("en", "{{name}}. Is that correct?")),
                CreatePrompt(
                    CatalogDialogPromptIds.FormLowConfidenceConfirm,
                    ("de", "Ich habe {{name}} verstanden. Ist das richtig?"),
                    ("en", "I understood {{name}}. Is that correct?")),
                CreatePrompt(
                    CatalogDialogPromptIds.FormConfirmationRepeat,
                    ("de", "Bitte sagen Sie ja oder nein."),
                    ("de@informal", "Bitte sag ja oder nein."),
                    ("en", "Please say yes or no.")),
                CreatePrompt(
                    CatalogDialogPromptIds.FormLaunch,
                    ("de", "Starte {{name}}."),
                    ("en", "Starting {{name}}.")),
                CreatePrompt(
                    CatalogDialogPromptIds.FormPrerequisitesNotMet,
                    ("de", "Das Formular {{name}} benötigt zuerst {{missingPrerequisites}}."),
                    ("en", "The form {{name}} requires {{missingPrerequisites}} first.")),
                CreatePrompt(
                    CatalogDialogPromptIds.FormHelp,
                    ("de@formal", "Sagen Sie alle Formulare, einen Namen, eine Nummer, wiederholen oder abbrechen."),
                    ("de@informal", "Sag alle Formulare, einen Namen, eine Nummer, wiederholen oder abbrechen."),
                    ("en", "Say all forms, a name, a number, repeat or cancel.")),
                CreatePrompt(
                    CatalogDialogPromptIds.FormCancelled,
                    ("de", "Formularauswahl abgebrochen."),
                    ("en", "Form selection cancelled.")),
                CreatePrompt(
                    CatalogDialogPromptIds.FormUnrecognized,
                    ("de", "Das habe ich nicht verstanden. Bitte wiederholen Sie oder sagen Sie Hilfe."),
                    ("de@informal", "Das habe ich nicht verstanden. Bitte wiederhole oder sag Hilfe."),
                    ("en", "I did not understand that. Please repeat or say help.")),
                CreatePrompt(
                    CatalogDialogPromptIds.FormNoInput,
                    ("de@formal", "Ich habe nichts gehört. Bitte sprechen Sie noch einmal."),
                    ("de@informal", "Ich habe nichts gehört. Bitte sprich noch einmal."),
                    ("en", "I didn't hear anything. Please speak again.")),
                CreatePrompt(
                    CatalogDialogPromptIds.FormReListen,
                    ("de", "Verstanden. Ich höre weiter zu."),
                    ("en", "Got it. I am still listening.")),
                CreatePrompt(
                    CatalogDialogPromptIds.FormCaptureFailedTerminal,
                    ("de", "Aufnahmefehler. Die Formularauswahl wird beendet."),
                    ("en", "Capture failed. Ending form selection.")),
                CreatePrompt(
                    CatalogDialogPromptIds.FormNoForms,
                    ("de", "Diese Anwendung hat keine Formulare."),
                    ("en", "This application has no forms.")),
                CreatePrompt(
                    CatalogDialogPromptIds.FormNoMatch,
                    ("de", "{{name}} wurde nicht gefunden."),
                    ("en", "{{name}} was not found.")),
                CreatePrompt(
                    CatalogDialogPromptIds.FormInvalidNumber,
                    ("de", "Bitte wählen Sie eine Zahl zwischen 1 und {{max}}."),
                    ("de@informal", "Bitte wähle eine Zahl zwischen 1 und {{max}}."),
                    ("en", "Please choose a number between 1 and {{max}}."))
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
