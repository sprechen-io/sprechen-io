using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.VoiceAssistant.Behavior.Tests.TestDoubles;
using Sprechen.Mda.Contracts.V1.Identifiers;

namespace Sprechen.VoiceAssistant.Behavior.Tests.Dialogs.SpeechAssistant;

[Collection(SpeechAssistantEndToEndTestCollection.Name)]
public sealed class SpeechAssistantCatalogLanguageChangeCommandEndToEndTests
{
    private static readonly TimeSpan EndToEndTimeout = TimeSpan.FromSeconds(10);

    [Fact]
    public async Task Workflow_ChangeLanguageCommand_ChangesCatalogLanguageAndContinuesInTheNewLanguage()
    {
        var fixture = new SpeechAssistantEndToEndFixture();
        var harness = new SpeechAssistantSelectionEndToEndHarness(fixture);
        var voiceSettings = new InMemoryVoiceActivationSettings();
        var speechInputClient = harness.SpeechInputClient;
        var textToSpeechPlayer = new RecordingTextToSpeechPlayer();
        var earconPlayer = new NoOpEarconPlayer();
        var userLanguageState = harness.UserLanguageState;

        // Die vorbereitete Zustimmung behält beim vorgeschalteten Spracheinstieg Deutsch bereits im ersten Angebot.
        await harness.EnqueueSessionEntryAndUtterancesAsync(5);
        speechInputClient.Queue.EnqueueTranscript("Okay, Hilfe.");
        speechInputClient.Queue.EnqueueTranscript("sprache wechseln englisch");
        speechInputClient.Queue.EnqueueTranscript("ja");
        speechInputClient.Queue.EnqueueTranscript("one", confidencePercent: 95);
        speechInputClient.Queue.EnqueueTranscript("hello world");

        var catalog = CreateCatalog(
            new VoiceDialogSettings { ConfirmationPolicy = ConfirmationPolicy.Never },
            CreateApplication("test-app", supportedLanguages: ["de", "en"]));
        var assistantContext = harness.CreateCatalogContext(catalog, textToSpeechPlayer, earconPlayer);

        await using var assistant = new SpeechAssistantService(assistantContext);

        await assistant.StartAsync(CancellationToken.None);

        await fixture.WaitUntilAsync(
            () => textToSpeechPlayer.Calls.Any(call => call.Text == "hello world" && call.LanguageCode == "en"),
            EndToEndTimeout);

        Assert.Equal("en", userLanguageState.SelectedIsoCode);
        Assert.Equal(PolitenessLevel.Formal, userLanguageState.SelectedPolitenessLevel);
        Assert.Contains(
            textToSpeechPlayer.Calls,
            call => call.Text.Contains("There is one application", StringComparison.Ordinal)
                && call.LanguageCode == "en");
        Assert.DoesNotContain(
            textToSpeechPlayer.Calls,
            call => call.Text.Contains("Settings", StringComparison.Ordinal));
        Assert.DoesNotContain(textToSpeechPlayer.Calls, call => call.Text.StartsWith("ENTRY-COMMAND(", StringComparison.Ordinal));
        Assert.DoesNotContain(textToSpeechPlayer.Calls, call => call.Text.StartsWith("CHOOSE-LANGUAGE(", StringComparison.Ordinal));
        Assert.DoesNotContain(textToSpeechPlayer.Calls, call => call.Text.StartsWith("ASK-POLITENESS(", StringComparison.Ordinal));
        Assert.DoesNotContain(textToSpeechPlayer.Calls, call => call.Text.StartsWith("WAKE-PROMPT(", StringComparison.Ordinal));
        Assert.DoesNotContain(textToSpeechPlayer.Calls, call => call.Text.StartsWith("CONFIRM(", StringComparison.Ordinal));
        Assert.Contains(textToSpeechPlayer.Calls, call => call.LanguageCode == "en" && call.Text.Contains("There is one application", StringComparison.Ordinal));
    }

    private static FormsCatalog CreateCatalog(VoiceDialogSettings settings, params ApplicationDescriptor[] applications)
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

    private static ApplicationDescriptor CreateApplication(string id, string[] supportedLanguages)
    {
        return new ApplicationDescriptor
        {
            ApplicationId = id,
            DisplayName = new LocalizedText
            {
                ["de"] = "Test Anwendung",
                ["en"] = "Test Application"
            },
            Description = new LocalizedText
            {
                ["de"] = "Test Anwendung Beschreibung",
                ["en"] = "Test application description"
            },
            SupportedLanguages = supportedLanguages.ToList(),
            DefaultLanguage = "de",
            Forms =
            [
                new FormDescriptor
                {
                    FormId = FormId.From("main-form"),
                    DisplayName = new LocalizedText
                    {
                        ["de"] = "Hauptformular",
                        ["en"] = "Main form"
                    },
                    Description = new LocalizedText
                    {
                        ["de"] = "Hauptformular",
                        ["en"] = "Main form"
                    },
                    LatestContractVersion = "1",
                    AvailableContractVersions = ["1"]
                }
            ]
        };
    }

    private static ApplicationSelectionDialog CreateSelectionDialog()
    {
        return SpeechAssistantSelectionEndToEndHarness.CreateSelectionDialog(
            new Dictionary<string, string>
            {
                [CatalogDialogPromptIds.AppAnnouncingSingle] = "Es gibt eine Anwendung: {{name}}.",
                [CatalogDialogPromptIds.AppListIntro] = "Verfügbare Anwendungen: {{count}}.",
                [CatalogDialogPromptIds.AppSearchResultsIntro] = "Gefunden: {{count}} Anwendungen für {{query}}.",
                [CatalogDialogPromptIds.AppHelp] = "Sagen Sie alle Anwendungen, Suche nach, Nummer, wiederholen oder abbrechen.",
                [CatalogDialogPromptIds.AppCancelled] = "Anwendungsauswahl abgebrochen.",
                [CatalogDialogPromptIds.AppChangeLanguage] = "Sagen Sie Sprache wechseln plus eine unterstützte Sprache.",
                [CatalogDialogPromptIds.AppNoApplications] = "Keine Anwendungen verfügbar.",
                [CatalogDialogPromptIds.AppNoSearchResults] = "Keine Anwendungen für {{query}} gefunden.",
                [CatalogDialogPromptIds.AppInvalidNumber] = "Bitte wählen Sie eine Zahl zwischen 1 und {{max}}.",
                [CatalogDialogPromptIds.AppNoDescription] = "Keine Beschreibung verfügbar.",
            },
            "There is one application: {{name}}.",
            "Say all applications, search for, number, repeat or cancel.");
    }
}
