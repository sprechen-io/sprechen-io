using Microsoft.Extensions.Logging.Abstractions;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.VoiceAssistant.Behavior.Tests.TestDoubles;

namespace Sprechen.VoiceAssistant.Behavior.Tests.Dialogs.SpeechAssistant;

[Collection(SpeechAssistantEndToEndTestCollection.Name)]
public sealed class SpeechAssistantLanguageSwitchEndToEndTests
{
    private static readonly TimeSpan EndToEndTimeout = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan SimulatedUserResponseDelay = TimeSpan.FromMilliseconds(50);

    [Fact]
    public async Task Workflow_SessionConfiguredEnglish_RunsVoiceCommandWithoutOnboardingPrompts()
    {
        await RunConfiguredLanguageWorkflowAsync(
            isoCode: "en",
            catalogCommand: "Okay please open application catalog",
            voiceCommand: "hello world",
            unexpectedPromptPrefixes:
            [
                "ENTRY-COMMAND(",
                "CHOOSE-LANGUAGE(",
                "LANGUAGE-CHANGED(",
                "ASK-POLITENESS(",
                "ASK-INTRO(",
                "WAKE-PROMPT(",
                "CONFIRM(",
                "DONE("
            ],
            assertEmptyWakeWordOverrides: true);
    }

    [Fact]
    public async Task Workflow_SessionConfiguredItalian_RunsVoiceCommandWithoutOnboardingPrompts()
    {
        await RunConfiguredLanguageWorkflowAsync(
            isoCode: "it",
            catalogCommand: "Okay per favore apri il catalogo delle applicazioni",
            voiceCommand: "ciao mondo",
            unexpectedPromptPrefixes:
            [
                "ENTRY-COMMAND(",
                "ASK-POLITENESS(",
                "ASK-INTRO(",
                "WAKE-PROMPT(",
                "CHOOSE-LANGUAGE(",
                "CONFIRM(",
                "DONE("
            ],
            assertEmptyWakeWordOverrides: false);
    }

    private static async Task RunConfiguredLanguageWorkflowAsync(
        string isoCode,
        string catalogCommand,
        string voiceCommand,
        string[] unexpectedPromptPrefixes,
        bool assertEmptyWakeWordOverrides)
    {
        var fixture = new SpeechAssistantEndToEndFixture();
        var messageBusLogger = new RecordingLogger<ClientMessageBus>();
        var messageBus = new ClientMessageBus(messageBusLogger);
        var interactionSignals = new ClientMessageBusSpeechInteractionSignals(messageBus);
        var voiceSettings = new InMemoryVoiceActivationSettings();
        var speechInputClient = new QueuedSpeechInputClient(SimulatedUserResponseDelay);
        var textToSpeechPlayer = new RecordingTextToSpeechPlayer();
        var earconPlayer = new NoOpEarconPlayer();
        var userLanguageState = new UserLanguageState();
        userLanguageState.SetSelectedIsoCode(isoCode);
        userLanguageState.SetSelectedPolitenessLevel(PolitenessLevel.Formal);

        // Die Zustimmung zur eingestellten Sprache wird vor dem Befehl zum Öffnen des Katalogs eingereiht.
        await fixture.EnqueueKeptSessionEntryLanguageAsync(speechInputClient, userLanguageState);
        await fixture.EnqueueUtterancesAsync(speechInputClient, 2);
        speechInputClient.Queue.EnqueueTranscript(catalogCommand);
        speechInputClient.Queue.EnqueueTranscript(voiceCommand);

        var wakeWordProvider = new FixedWakeWordProvider(["Okay"]);

        var assistantContext = SpeechAssistantContextTestFactory.Create(
            interactionSignals,
            SpeechAssistantContextTestFactory.CreateSetup(userLanguageState),
            new(speechInputClient),
            new(textToSpeechPlayer, earconPlayer),
            wakeWordProvider,
            SpeechAssistantContextTestFactory.CreateDialogs(
                new FixedFormsCatalogDialog("test-app", "Test Application"),
                new FixedFormSelectionDialog("main-form"),
                new EchoVoiceCommandDialog(speechInputClient, textToSpeechPlayer)),
            NullLogger<SpeechAssistantService>.Instance);

        await using var assistant = new SpeechAssistantService(assistantContext);

        await assistant.StartAsync(CancellationToken.None);

        await fixture.WaitUntilAsync(
            () => textToSpeechPlayer.Calls.Any(call => call.Text == voiceCommand && call.LanguageCode == isoCode),
            EndToEndTimeout);

        Assert.Equal(isoCode, userLanguageState.SelectedIsoCode);
        Assert.Equal(PolitenessLevel.Formal, userLanguageState.SelectedPolitenessLevel);

        foreach (var prefix in unexpectedPromptPrefixes)
        {
            Assert.DoesNotContain(textToSpeechPlayer.Calls, call => call.Text.StartsWith(prefix, StringComparison.Ordinal));
        }

        if (assertEmptyWakeWordOverrides)
        {
            var storedWakeWords = await voiceSettings.GetWakeWordActivationFormsOverrideAsync(CancellationToken.None);
            Assert.Empty(storedWakeWords);
        }
    }
}


