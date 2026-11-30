using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.Speech.TestDoubles.FormSelectionTestCatalog;
using static Sprechen.VoiceAssistant.Behavior.Tests.Dialogs.SpeechAssistant.SpeechAssistantApplicationCatalogBuilder;

namespace Sprechen.VoiceAssistant.Behavior.Tests.Dialogs.SpeechAssistant;

internal static class SpeechAssistantPostWakeTestCatalog
{
    internal const string AppName = "Beispiel";

    internal static FormsCatalog CreatePostWakeCatalog()
        => CreateCatalog(
            new VoiceDialogSettings { ConfirmationPolicy = ConfirmationPolicy.Never },
            CreateSelectionDialog(CreatePrompt(
                CatalogDialogPromptIds.AppUnrecognized,
                ("de", "Das habe ich nicht verstanden. Bitte wiederholen Sie oder sagen Sie Hilfe."))),
            CreateApplication("sample.application", AppName));

    internal static FormsCatalog CreateTurnFeedbackCatalog(string cancelledPrompt, string unrecognizedPrompt)
        => CreateCatalog(
            new VoiceDialogSettings { ConfirmationPolicy = ConfirmationPolicy.Never },
            CreateTurnFeedbackSelectionDialog(cancelledPrompt, unrecognizedPrompt),
            CreateTurnFeedbackApplication());

    private static ApplicationDescriptor CreateTurnFeedbackApplication()
    {
        return new ApplicationDescriptor
        {
            ApplicationId = "beispiel.app",
            DisplayName = new LocalizedText { ["de"] = AppName, ["en"] = AppName },
            Description = new LocalizedText { ["de"] = $"{AppName} Beschreibung", ["en"] = $"{AppName} description" },
            SupportedLanguages = ["de", "en"],
            DefaultLanguage = "de",
            Forms = [CreateMainForm(bilingual: true)]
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
