using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.Speech.TestDoubles.FormSelectionTestCatalog;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class FormSelectionDialogTestCatalog
{
    internal static FormsCatalog Create(VoiceDialogSettings? settings = null, ApplicationDescriptor? application = null)
        => FormSelectionTestCatalog.Create(
            settings ?? new VoiceDialogSettings { ConfirmationPolicy = ConfirmationPolicy.Never },
            application ?? CreateApplication(("a", "Alpha"), ("b", "Beta")),
            ["de", "en", "fr", "es", "it"],
            FormsCatalogIntentTestCatalog.IntentVariant.FormsCatalog,
            CreatePrompts());

    internal static ApplicationDescriptor CreateApplication(params (string Id, string DisplayName)[] forms)
        => FormSelectionTestCatalog.CreateApplication("multi", "de", forms);

    private static List<CatalogVoicePrompt> CreatePrompts()
        =>
        [
            CreatePrompt(
                CatalogDialogPromptIds.FormAnnouncing,
                ("de@formal", "Diese Anwendung hat {{count}} Formulare. Sagen Sie 'alle Formulare' für eine Liste."),
                ("de@informal", "Diese Anwendung hat {{count}} Formulare. Sag 'alle Formulare' für eine Liste."),
                ("en", "This application has {{count}} forms. Say 'all forms' for a list.")),
            FormSingle(),
            CreatePrompt(
                CatalogDialogPromptIds.FormListIntro,
                ("de", "Verfügbare Formulare: {{count}}."),
                ("en", "Available forms: {{count}}.")),
            FormListItem(),
            CreatePrompt(
                CatalogDialogPromptIds.FormListSelectPrompt,
                ("de", "Sagen Sie die Nummer oder den Namen."),
                ("de@informal", "Sag die Nummer oder den Namen."),
                ("en", "Say the number or name.")),
            FormConfirmation(),
            FormLowConfidenceConfirm(),
            CreatePrompt(
                CatalogDialogPromptIds.FormConfirmationRepeat,
                ("de", "Bitte sagen Sie ja oder nein."),
                ("de@informal", "Bitte sag ja oder nein."),
                ("en", "Please say yes or no.")),
            FormLaunch(),
            CreatePrompt(
                CatalogDialogPromptIds.FormPrerequisitesNotMet,
                ("de", "Das Formular {{name}} benötigt zuerst {{missingPrerequisites}}."),
                ("en", "The form {{name}} requires {{missingPrerequisites}} first.")),
            CreatePrompt(
                CatalogDialogPromptIds.FormHelp,
                ("de@formal", "Sagen Sie alle Formulare, einen Namen, eine Nummer, wiederholen oder abbrechen."),
                ("de@informal", "Sag alle Formulare, einen Namen, eine Nummer, wiederholen oder abbrechen."),
                ("en", "Say all forms, a name, a number, repeat or cancel.")),
            FormCancelled(),
            CreatePrompt(
                CatalogDialogPromptIds.FormUnrecognized,
                ("de", "Das habe ich nicht verstanden. Bitte wiederholen Sie oder sagen Sie Hilfe."),
                ("de@informal", "Das habe ich nicht verstanden. Bitte wiederhole oder sag Hilfe."),
                ("en", "I did not understand that. Please repeat or say help.")),
            FormNoInput(),
            FormReListen(),
            CreatePrompt(
                CatalogDialogPromptIds.FormCaptureFailedTerminal,
                ("de", "Aufnahmefehler. Die Formularauswahl wird beendet."),
                ("en", "Capture failed. Ending form selection.")),
            FormNoForms(),
            FormNoMatch(),
            CreatePrompt(
                CatalogDialogPromptIds.FormInvalidNumber,
                ("de", "Bitte wählen Sie eine Zahl zwischen 1 und {{max}}."),
                ("de@informal", "Bitte wähle eine Zahl zwischen 1 und {{max}}."),
                ("en", "Please choose a number between 1 and {{max}}."))
        ];
}
