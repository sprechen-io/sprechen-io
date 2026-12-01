using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.Speech.TestDoubles.FormSelectionTestCatalog;

namespace Sprechen.VoiceAssistant.Behavior.Tests.Dialogs.SpeechAssistant;

internal sealed class SpeechAssistantCatalogBuilder
{
    internal FormsCatalog CreateMultiFormCatalog(
        string applicationId,
        string defaultLanguage,
        VoiceDialogSettings voiceDialogSettings,
        params (string FormId, string DisplayName)[] forms)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(applicationId);
        ArgumentException.ThrowIfNullOrWhiteSpace(defaultLanguage);
        ArgumentNullException.ThrowIfNull(voiceDialogSettings);

        return Create(
            voiceDialogSettings,
            CreateApplication(applicationId, defaultLanguage, forms),
            ["de", "en"],
            FormsCatalogIntentTestCatalog.IntentVariant.SpeechAssistant,
            CreatePrompts());
    }

    private static List<CatalogVoicePrompt> CreatePrompts()
        =>
        [
            CreatePrompt(
                CatalogDialogPromptIds.FormAnnouncing,
                ("de@formal", "Diese Anwendung hat {{count}} Formulare. Sagen Sie alle Formulare fuer eine Liste."),
                ("de@informal", "Diese Anwendung hat {{count}} Formulare. Sag alle Formulare fuer eine Liste."),
                ("en", "This application has {{count}} forms. Say all forms for a list.")),
            FormSingle(),
            CreatePrompt(
                CatalogDialogPromptIds.FormListIntro,
                ("de", "Verfuegbare Formulare: {{count}}."),
                ("en", "Available forms: {{count}}.")),
            FormListItem(),
            CreatePrompt(
                CatalogDialogPromptIds.FormListSelectPrompt,
                ("de", "Sagen Sie die Nummer oder den Namen."),
                ("en", "Say the number or name.")),
            FormConfirmation(),
            FormLowConfidenceConfirm(),
            CreatePrompt(
                CatalogDialogPromptIds.FormExplicitAuthorization,
                ("de@formal", "Ich habe Ihr „Ja“ verstanden, aber nicht sicher genug, um {{name}} zu öffnen. Sagen Sie bitte noch einmal „ja“. Alternativ sagen Sie „Öffnen Sie {{name}}“ oder „Nummer {{number}}“. Sie können auch „nein“ oder „abbrechen“ sagen."),
                ("de@informal", "Ich habe dein „Ja“ verstanden, aber nicht sicher genug, um {{name}} zu öffnen. Sag bitte noch einmal „ja“. Alternativ sag „Öffne {{name}}“ oder „Nummer {{number}}“. Du kannst auch „nein“ oder „abbrechen“ sagen."),
                ("en", "I heard your yes, but not clearly enough to open {{name}}. Please say yes again. Alternatively, say open {{name}} or number {{number}}. You can also say no or cancel.")),
            CreatePrompt(
                CatalogDialogPromptIds.FormVerificationUnavailable,
                ("de@formal", "Ich habe Ihr „Ja“ verstanden, konnte die Erkennung aber technisch nicht sicher prüfen. Sagen Sie bitte noch einmal „ja“. Alternativ sagen Sie „Öffnen Sie {{name}}“ oder „Nummer {{number}}“. Sie können auch „nein“ oder „abbrechen“ sagen."),
                ("de@informal", "Ich habe dein „Ja“ verstanden, konnte die Erkennung aber technisch nicht sicher prüfen. Sag bitte noch einmal „ja“. Alternativ sag „Öffne {{name}}“ oder „Nummer {{number}}“. Du kannst auch „nein“ oder „abbrechen“ sagen."),
                ("en", "I heard your yes, but could not verify recognition reliably. Please say yes again. Alternatively, say open {{name}} or number {{number}}. You can also say no or cancel.")),
            CreatePrompt(
                CatalogDialogPromptIds.FormInitialConfirmationHelp,
                ("de@formal", "Sie bestätigen das Formular {{name}}. Sagen Sie „ja“, um es zu öffnen, „nein“, um zur Auswahl zurückzukehren, oder „abbrechen“."),
                ("de@informal", "Du bestätigst das Formular {{name}}. Sag „ja“, um es zu öffnen, „nein“, um zur Auswahl zurückzukehren, oder „abbrechen“."),
                ("en", "You are confirming the form {{name}}. Say yes to open it, no to return to selection, or cancel.")),
            CreatePrompt(
                CatalogDialogPromptIds.FormExplicitAuthorizationHelp,
                ("de@formal", "Sie bestätigen das Formular {{name}}. Sagen Sie „ja“, „Öffnen Sie {{name}}“ oder „Nummer {{number}}“, um es zu öffnen. Sagen Sie „nein“, um zur Auswahl zurückzukehren, oder „abbrechen“."),
                ("de@informal", "Du bestätigst das Formular {{name}}. Sag „ja“, „Öffne {{name}}“ oder „Nummer {{number}}“, um es zu öffnen. Sag „nein“, um zur Auswahl zurückzukehren, oder „abbrechen“."),
                ("en", "You are confirming the form {{name}}. Say yes, open {{name}}, or number {{number}} to open it. Say no to return to selection, or cancel.")),
            CreatePrompt(
                CatalogDialogPromptIds.FormConfidenceFaultRetryHelp,
                ("de@formal", "Die Erkennung konnte Ihr „Ja“ nicht sicher prüfen. Sagen Sie „ja“, „Öffnen Sie {{name}}“ oder „Nummer {{number}}“, um das Formular zu öffnen. Sagen Sie „nein“, um zur Auswahl zurückzukehren, oder „abbrechen“."),
                ("de@informal", "Die Erkennung konnte dein „Ja“ nicht sicher prüfen. Sag „ja“, „Öffne {{name}}“ oder „Nummer {{number}}“, um das Formular zu öffnen. Sag „nein“, um zur Auswahl zurückzukehren, oder „abbrechen“."),
                ("en", "Recognition could not reliably verify your yes. Say yes, open {{name}}, or number {{number}} to open the form. Say no to return to selection, or cancel.")),
            CreatePrompt(
                CatalogDialogPromptIds.FormNotOpenedReselect,
                ("de@formal", "Das Formular {{name}} wurde nicht geöffnet. Wählen Sie erneut per Name oder Nummer, oder sagen Sie „abbrechen“."),
                ("de@informal", "Das Formular {{name}} wurde nicht geöffnet. Wähle erneut per Name oder Nummer, oder sag „abbrechen“."),
                ("en", "The form {{name}} was not opened. Choose again by name or number, or say cancel.")),
            CreatePrompt(
                CatalogDialogPromptIds.FormVerificationFailedTerminal,
                ("de", "Bestätigungen können derzeit nicht zuverlässig geprüft werden. Das Formular {{name}} wurde nicht geöffnet. Die Formularauswahl ist beendet."),
                ("en", "Confirmations cannot currently be verified reliably. The form {{name}} was not opened. Form selection has ended.")),
            CreatePrompt(
                CatalogDialogPromptIds.FormRepairExhaustedTerminal,
                ("de", "Das Formular {{name}} konnte nicht eindeutig bestätigt werden und wurde nicht geöffnet. Die Formularauswahl ist beendet."),
                ("en", "The form {{name}} could not be confirmed unambiguously and was not opened. Form selection has ended.")),
            CreatePrompt(
                CatalogDialogPromptIds.FormCaptureFailedTerminal,
                ("de", "Die Spracherkennung ist derzeit nicht verfügbar. Es wurde kein Formular geöffnet. Die Formularauswahl ist beendet."),
                ("en", "Speech recognition is currently unavailable. No form was opened. Form selection has ended.")),
            CreatePrompt(
                CatalogDialogPromptIds.FormConfirmationRepeat,
                ("de", "Bitte sagen Sie ja oder nein."),
                ("en", "Please say yes or no.")),
            FormLaunch(),
            CreatePrompt(
                CatalogDialogPromptIds.FormPrerequisitesNotMet,
                ("de", "Das Formular {{name}} benoetigt zuerst {{missingPrerequisites}}."),
                ("en", "The form {{name}} requires {{missingPrerequisites}} first.")),
            CreatePrompt(
                CatalogDialogPromptIds.FormHelp,
                ("de@formal", "Sagen Sie alle Formulare, Name, Nummer, wiederholen oder abbrechen."),
                ("de@informal", "Sag alle Formulare, Name, Nummer, wiederholen oder abbrechen."),
                ("en", "Say all forms, name, number, repeat or cancel.")),
            FormCancelled(),
            FormNoInput(),
            FormReListen(),
            FormNoForms(),
            FormNoMatch(),
            CreatePrompt(
                CatalogDialogPromptIds.FormInvalidNumber,
                ("de", "Bitte waehlen Sie eine Zahl zwischen 1 und {{max}}."),
                ("en", "Please choose a number between 1 and {{max}}."))
        ];
}
