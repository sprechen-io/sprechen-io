using Microsoft.Extensions.Logging.Abstractions;
using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Behavior.Tests.Dialogs.SpeechAssistant.SpeechAssistantCatalogAmbiguityTestCatalog;
using static Sprechen.VoiceAssistant.Behavior.Tests.Dialogs.SpeechAssistant.SpeechAssistantCatalogAmbiguityTestInteraction;

namespace Sprechen.VoiceAssistant.Behavior.Tests.Dialogs.SpeechAssistant;

[Collection(SpeechAssistantEndToEndTestCollection.Name)]
public sealed class SpeechAssistantCatalogAmbiguityWorkflowTests
{
    [Fact]
    public async Task Workflow_ThreeAmbiguousApplications_AnnouncesStableOrderAndLaunchesOnlyAfterUniqueNumber()
    {
        var fixture = new SpeechAssistantEndToEndFixture();
        var catalog = CreateCatalog(
            ConfirmationPolicy.Always,
            CreateApplication("reise-alpha", "Reise Alpha"),
            CreateApplication("reise-beta", "Reise Beta"),
            CreateApplication("reise-gamma", "Reise Gamma"),
            CreateApplication("werkzeuge", "Werkzeuge"));
        var catalogClient = new FixedFormsCatalogDataClient(catalog);
        var userLanguageState = CreateGermanUserLanguageState();
        var messageBus = new ClientMessageBus(NullLogger<ClientMessageBus>.Instance);
        var interactionSignals = new ClientMessageBusSpeechInteractionSignals(messageBus);
        var speechInputClient = new QueuedSpeechInputClient(SimulatedUserResponseDelay);
        var textToSpeechPlayer = new RecordingTextToSpeechPlayer();

        // Die vorbereitete Zustimmung behält beim vorgeschalteten Spracheinstieg Deutsch bereits im ersten Angebot.
        await fixture.EnqueueKeptSessionEntryLanguageAsync(speechInputClient, userLanguageState);
        await fixture.EnqueueUtterancesAsync(speechInputClient, 5);
        speechInputClient.EnqueueTranscript("Okay");
        speechInputClient.EnqueueTranscript("Reise", confidencePercent: 95);
        speechInputClient.EnqueueTranscript("zwei", confidencePercent: 95);
        speechInputClient.EnqueueTranscript("ja", confidencePercent: 95);
        speechInputClient.EnqueueTranscript("Nachfolger erreicht");

        var catalogDialog = FormsCatalogDialogTestFactory.Create(
            interactionSignals,
            speechInputClient,
            textToSpeechPlayer,
            catalogClient,
            new FormsCatalogIntentParser(new FormsCatalogIntentMatcher(), CatalogIntentParserFixtures.LanguageTargets, CatalogIntentParserFixtures.LanguageCatalog),
            userLanguageState);
        var assistantContext = SpeechAssistantContextTestFactory.Create(
            interactionSignals,
            SpeechAssistantContextTestFactory.CreateSetup(userLanguageState, catalogClient),
            new(speechInputClient),
            new(textToSpeechPlayer, new NoOpEarconPlayer()),
            new FixedWakeWordProvider(["Okay"]),
            SpeechAssistantContextTestFactory.CreateDialogs(
                catalogDialog,
                new FixedFormSelectionDialog("main-form"),
                new EchoVoiceCommandDialog(speechInputClient, textToSpeechPlayer)),
            NullLogger<SpeechAssistantService>.Instance);

        await using var assistant = new SpeechAssistantService(assistantContext);
        await assistant.StartAsync(CancellationToken.None);

        await fixture.WaitUntilAsync(
            () => textToSpeechPlayer.Calls.Any(call => call.Text == "Nachfolger erreicht"),
            EndToEndTimeout);

        var spoken = textToSpeechPlayer.Calls.Select(call => call.Text).ToArray();
        var ambiguityIndex = FindIndex(spoken, "Ich habe 3 passende Anwendungen gefunden.");
        var firstIndex = FindIndex(spoken, "Nummer 1: Reise Alpha.", ambiguityIndex + 1);
        var secondIndex = FindIndex(spoken, "Nummer 2: Reise Beta.", firstIndex + 1);
        var thirdIndex = FindIndex(spoken, "Nummer 3: Reise Gamma.", secondIndex + 1);
        var selectPromptIndex = FindIndex(spoken, ListSelectPrompt, thirdIndex + 1);
        var confirmationIndex = FindIndex(spoken, "Reise Beta. Ist das richtig?", selectPromptIndex + 1);
        var launchIndex = FindIndex(spoken, "Starte Reise Beta.", confirmationIndex + 1);

        Assert.True(ambiguityIndex >= 0, DescribeCalls(spoken));
        Assert.True(firstIndex > ambiguityIndex, DescribeCalls(spoken));
        Assert.True(secondIndex > firstIndex, DescribeCalls(spoken));
        Assert.True(thirdIndex > secondIndex, DescribeCalls(spoken));
        Assert.True(selectPromptIndex > thirdIndex, DescribeCalls(spoken));
        Assert.True(confirmationIndex > selectPromptIndex, DescribeCalls(spoken));
        Assert.True(launchIndex > confirmationIndex, DescribeCalls(spoken));

        var ambiguityWindow = spoken[(ambiguityIndex + 1)..confirmationIndex];
        Assert.Equal(1, ambiguityWindow.Count(text => text == "Nummer 1: Reise Alpha."));
        Assert.Equal(1, ambiguityWindow.Count(text => text == "Nummer 2: Reise Beta."));
        Assert.Equal(1, ambiguityWindow.Count(text => text == "Nummer 3: Reise Gamma."));
        Assert.DoesNotContain(ambiguityWindow, text => text.Contains("Ist das richtig", StringComparison.Ordinal));
        Assert.DoesNotContain(ambiguityWindow, text => text.StartsWith("Starte ", StringComparison.Ordinal));
    }
}
