using Microsoft.Extensions.Logging.Abstractions;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.VoiceAssistant.Behavior.Tests.Dialogs.SpeechAssistant;

internal sealed class SpeechAssistantSelectionEndToEndHarness
{
    private readonly SpeechAssistantEndToEndFixture fixture;

    internal SpeechAssistantSelectionEndToEndHarness(
        SpeechAssistantEndToEndFixture fixture,
        PolitenessLevel? initialPoliteness = PolitenessLevel.Formal)
    {
        this.fixture = fixture;
        var messageBus = new ClientMessageBus(NullLogger<ClientMessageBus>.Instance);
        InteractionSignals = new ClientMessageBusSpeechInteractionSignals(messageBus);
        SpeechInputClient = new QueuedSpeechInputClient(TimeSpan.FromMilliseconds(50));
        UserLanguageState = new UserLanguageState();
        UserLanguageState.SetSelectedIsoCode("de");
        UserLanguageState.SetSelectedPolitenessLevel(initialPoliteness);
    }

    internal ISpeechInteractionSignals InteractionSignals { get; }
    internal QueuedSpeechInputClient SpeechInputClient { get; }
    internal UserLanguageState UserLanguageState { get; }

    internal async Task EnqueueSessionEntryAndUtterancesAsync(
        int utteranceCount,
        params (string Text, int? ConfidencePercent)[] transcripts)
    {
        // Die Zustimmung zur Sprache wird vor den Eingaben für den Dialog eingereiht.
        await fixture.EnqueueKeptSessionEntryLanguageAsync(SpeechInputClient, UserLanguageState);
        await fixture.EnqueueUtterancesAsync(SpeechInputClient, utteranceCount, transcripts);
    }

    internal SpeechAssistantContext CreateCatalogContext(
        FormsCatalog catalog,
        RecordingTextToSpeechPlayer textToSpeechPlayer,
        IEarconPlayer earconPlayer,
        string[]? wakeWordActivationForms = null)
    {
        var catalogDialog = FormsCatalogDialogTestFactory.Create(
            InteractionSignals,
            SpeechInputClient,
            textToSpeechPlayer,
            new FixedFormsCatalogDataClient(catalog),
            CreateCatalogIntentParser(),
            UserLanguageState);

        return CreateContext(
            textToSpeechPlayer,
            earconPlayer,
            catalogDialog,
            new FixedFormSelectionDialog("main-form"),
            wakeWordActivationForms: wakeWordActivationForms);
    }

    internal SpeechAssistantContext CreateContext(
        RecordingTextToSpeechPlayer textToSpeechPlayer,
        IEarconPlayer earconPlayer,
        IFormsCatalogDialog catalogDialog,
        IFormSelectionDialog formSelectionDialog,
        IVoiceCommandDialog? voiceCommandDialog = null,
        string[]? wakeWordActivationForms = null)
    {
        return SpeechAssistantContextTestFactory.Create(
            InteractionSignals,
            SpeechAssistantContextTestFactory.CreateSetup(UserLanguageState),
            new(SpeechInputClient),
            new(textToSpeechPlayer, earconPlayer),
            new FixedWakeWordProvider(wakeWordActivationForms ?? ["Okay"]),
            SpeechAssistantContextTestFactory.CreateDialogs(
                catalogDialog,
                formSelectionDialog,
                voiceCommandDialog ?? new EchoVoiceCommandDialog(SpeechInputClient, textToSpeechPlayer)),
            NullLogger<SpeechAssistantService>.Instance);
    }

    internal static FormsCatalogIntentParser CreateCatalogIntentParser()
    {
        return CatalogIntentParserFixtures.CreateParser();
    }

    internal static ApplicationSelectionDialog CreateSelectionDialog(
        IReadOnlyDictionary<string, string> germanPrompts,
        string singleApplicationEnglish,
        string helpEnglish,
        CatalogVoicePrompt? unrecognizedPrompt = null)
    {
        CatalogVoicePrompt LocalizedPrompt(string id, string english) => CreatePrompt(id, germanPrompts[id], english);

        var prompts = new List<CatalogVoicePrompt>
        {
            LocalizedPrompt(CatalogDialogPromptIds.AppAnnouncingSingle, singleApplicationEnglish),
            CreatePrompt(CatalogDialogPromptIds.AppAnnouncingMultiple,
                "Es gibt {{count}} Anwendungen. Ich nenne sie jetzt.",
                "There are {{count}} applications. Here they are."),
            LocalizedPrompt(CatalogDialogPromptIds.AppListIntro, "Available applications: {{count}}."),
            CreatePrompt(CatalogDialogPromptIds.AppListItem, "Nummer {{number}}: {{name}}.", "Number {{number}}: {{name}}."),
            CreatePrompt(CatalogDialogPromptIds.AppListSelectPrompt, "Sagen Sie die Nummer oder den Namen.", "Say the number or name."),
            LocalizedPrompt(CatalogDialogPromptIds.AppSearchResultsIntro, "Found {{count}} applications for {{query}}."),
            CreatePrompt(CatalogDialogPromptIds.AppSearchResultsItem, "Nummer {{number}}: {{name}}.", "Number {{number}}: {{name}}."),
            CreatePrompt(CatalogDialogPromptIds.AppConfirmation, "{{name}}. Ist das richtig?", "{{name}}. Is that correct?"),
            CreatePrompt(CatalogDialogPromptIds.AppConfirmationRepeat, "Bitte sagen Sie ja oder nein.", "Please say yes or no."),
            CreatePrompt(CatalogDialogPromptIds.AppLaunch, "Starte {{name}}.", "Starting {{name}}."),
            LocalizedPrompt(CatalogDialogPromptIds.AppHelp, helpEnglish),
            LocalizedPrompt(CatalogDialogPromptIds.AppCancelled, "Application selection cancelled."),
            LocalizedPrompt(CatalogDialogPromptIds.AppChangeLanguage, "Say change language plus a supported language.")
        };

        if (unrecognizedPrompt is not null)
        {
            prompts.Add(unrecognizedPrompt);
        }

        prompts.AddRange([
            CreatePrompt(CatalogDialogPromptIds.AppNoInput,
                "Ich habe nichts gehört. Bitte sprechen Sie noch einmal.",
                "I didn't hear anything. Please speak again."),
            CreatePrompt(CatalogDialogPromptIds.AppReListen,
                "Verstanden. Ich höre weiter zu.",
                "Got it. I am still listening."),
            LocalizedPrompt(CatalogDialogPromptIds.AppNoApplications, "No applications are available."),
            LocalizedPrompt(CatalogDialogPromptIds.AppNoSearchResults, "No applications found for {{query}}."),
            CreatePrompt(CatalogDialogPromptIds.AppNoMatch, "{{name}} wurde nicht gefunden.", "{{name}} was not found."),
            LocalizedPrompt(CatalogDialogPromptIds.AppInvalidNumber, "Please choose a number between 1 and {{max}}."),
            LocalizedPrompt(CatalogDialogPromptIds.AppNoDescription, "No description available.")
        ]);

        return new ApplicationSelectionDialog
        {
            SchemaVersion = "1",
            ModelVersion = "1",
            SelectionDialogId = "default.selectionDialog",
            SupportedLanguages = ["de", "en"],
            DefaultLanguage = "de",
            StrictLocalization = true,
            Prompts = prompts,
            Intents = [.. SpeechAssistantCatalogIntentHints.CreateIntents()],
            NumberWords = [.. SpeechAssistantCatalogIntentHints.CreateNumberWords()]
        };
    }

    internal static CatalogVoicePrompt CreatePrompt(string id, string german, string english)
    {
        return new CatalogVoicePrompt
        {
            PromptId = id,
            Text = new LocalizedText { ["de"] = german, ["en"] = english }
        };
    }
}
