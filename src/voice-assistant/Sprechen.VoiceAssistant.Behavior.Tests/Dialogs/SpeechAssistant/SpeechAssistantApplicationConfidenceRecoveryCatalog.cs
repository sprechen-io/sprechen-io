using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.Identifiers;

namespace Sprechen.VoiceAssistant.Behavior.Tests.Dialogs.SpeechAssistant;

internal static class SpeechAssistantApplicationConfidenceRecoveryCatalog
{
    internal const string SelectedApplicationName = "Einfaches Beispiel";
    internal const string OtherApplicationName = "Komplexes Beispiel";

    internal static FormsCatalog Create(ConfirmationPolicy confirmationPolicy)
    {
        return new FormsCatalog
        {
            SchemaVersion = "1",
            CatalogVersion = "1",
            VoiceDialogSettings = SpeechAssistantConfidenceRecoveryScenario.CreateVoiceDialogSettings(confirmationPolicy),
            SelectionDialog = CreateSelectionDialog(),
            Applications =
            [
                CreateApplication("alpha-target", SelectedApplicationName),
                CreateApplication("beta-other", OtherApplicationName)
            ]
        };
    }

    private static ApplicationSelectionDialog CreateSelectionDialog()
    {
        return new ApplicationSelectionDialog
        {
            SchemaVersion = "1",
            ModelVersion = "5",
            SelectionDialogId = "selection-confidence-recovery.behavior-test",
            SupportedLanguages = ["de"],
            DefaultLanguage = "de",
            StrictLocalization = true,
            Prompts =
            [
                CreatePrompt(CatalogDialogPromptIds.AppAnnouncingMultiple, "Es gibt {{count}} Anwendungen."),
                CreatePrompt(CatalogDialogPromptIds.AppConfirmation, "{{name}}. Ist das richtig?"),
                CreatePrompt(CatalogDialogPromptIds.AppLowConfidenceConfirm, "Ich habe {{name}} verstanden. Ist das richtig?"),
                CreatePrompt(CatalogDialogPromptIds.AppConfirmationRepeat, "Bitte sagen Sie ja oder nein."),
                CreatePrompt(CatalogDialogPromptIds.AppExplicitAuthorization, "Ich habe Ihr „Ja“ verstanden, aber nicht sicher genug, um {{name}} zu öffnen. Sagen Sie bitte noch einmal „ja“. Alternativ sagen Sie „Öffnen Sie {{name}}“ oder „Nummer {{number}}“. Sie können auch „nein“ oder „abbrechen“ sagen."),
                CreatePrompt(CatalogDialogPromptIds.AppVerificationUnavailable, "Ich habe Ihr „Ja“ verstanden, konnte die Erkennung aber technisch nicht sicher prüfen. Sagen Sie bitte noch einmal „ja“. Alternativ sagen Sie „Öffnen Sie {{name}}“ oder „Nummer {{number}}“. Sie können auch „nein“ oder „abbrechen“ sagen."),
                CreatePrompt(CatalogDialogPromptIds.AppNotOpenedReselect, "{{name}} wurde nicht geöffnet. Wählen Sie erneut per Name oder Nummer."),
                CreatePrompt(CatalogDialogPromptIds.AppVerificationFailedTerminal, "Bestätigungen können derzeit nicht zuverlässig geprüft werden. {{name}} wurde nicht geöffnet. Die Anwendungsauswahl ist beendet."),
                CreatePrompt(CatalogDialogPromptIds.AppRepairExhaustedTerminal, "{{name}} konnte nicht eindeutig bestätigt werden und wurde nicht geöffnet. Die Anwendungsauswahl ist beendet."),
                CreatePrompt(CatalogDialogPromptIds.AppCaptureFailedTerminal, "Die Spracherkennung ist derzeit nicht verfügbar. Es wurde keine Anwendung geöffnet. Die Anwendungsauswahl ist beendet."),
                CreatePrompt(CatalogDialogPromptIds.AppLaunch, "Starte {{name}}."),
                CreatePrompt(CatalogDialogPromptIds.AppNoInput, "Ich habe nichts gehört. Bitte sprechen Sie noch einmal."),
                CreatePrompt(CatalogDialogPromptIds.AppReListen, "Verstanden. Ich höre weiter zu."),
                CreatePrompt(CatalogDialogPromptIds.AppCancelled, "Anwendungsauswahl abgebrochen."),
                CreatePrompt(CatalogDialogPromptIds.AppHelp, "Sagen Sie Name, Nummer, wiederholen oder abbrechen."),
                CreatePrompt(CatalogDialogPromptIds.AppListIntro, "Verfügbare Anwendungen: {{count}}."),
                CreatePrompt(CatalogDialogPromptIds.AppListItem, "Nummer {{number}}: {{name}}."),
                CreatePrompt(CatalogDialogPromptIds.AppListSelectPrompt, "Sagen Sie die Nummer oder den Namen."),
                CreatePrompt(CatalogDialogPromptIds.AppUnrecognized, "Das habe ich nicht verstanden. Bitte wiederholen Sie."),
                CreatePrompt(CatalogDialogPromptIds.AppNoMatch, "{{name}} wurde nicht gefunden."),
                CreatePrompt(CatalogDialogPromptIds.AppInvalidNumber, "Bitte wählen Sie eine Zahl zwischen 1 und {{max}}.")
            ],
            Intents = [.. SpeechAssistantCatalogIntentHints.CreateIntents()],
            NumberWords = [.. SpeechAssistantCatalogIntentHints.CreateNumberWords()]
        };
    }

    private static ApplicationDescriptor CreateApplication(string id, string displayName)
    {
        return new ApplicationDescriptor
        {
            ApplicationId = id,
            DisplayName = new LocalizedText { ["de"] = displayName },
            Description = new LocalizedText { ["de"] = displayName },
            SupportedLanguages = ["de"],
            DefaultLanguage = "de",
            Forms =
            [
                new FormDescriptor
                {
                    FormId = FormId.From($"{id}-form"),
                    DisplayName = new LocalizedText { ["de"] = $"Formular {displayName}" },
                    Description = new LocalizedText { ["de"] = $"Formular {displayName}" },
                    LatestContractVersion = "1",
                    AvailableContractVersions = ["1"],
                    Sequence = 1
                }
            ]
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
