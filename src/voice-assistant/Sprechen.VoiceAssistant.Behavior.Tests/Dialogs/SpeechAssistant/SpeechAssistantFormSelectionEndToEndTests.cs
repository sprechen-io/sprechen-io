using Microsoft.Extensions.Logging.Abstractions;
using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Behavior.Tests.Dialogs.SpeechAssistant.SpeechAssistantCatalogAmbiguityTestCatalog;
using static Sprechen.VoiceAssistant.Behavior.Tests.Dialogs.SpeechAssistant.SpeechAssistantCatalogAmbiguityTestInteraction;

namespace Sprechen.VoiceAssistant.Behavior.Tests.Dialogs.SpeechAssistant;

[Collection(SpeechAssistantEndToEndTestCollection.Name)]
public sealed class SpeechAssistantFormSelectionEndToEndTests
{
    [Fact]
    public async Task FormSelectionDialog_ThreeForms_AnnouncesEveryStableNumberAndDoesNotPreselect()
    {
        var fixture = new SpeechAssistantEndToEndFixture();
        var catalog = CreateCatalog(
            ConfirmationPolicy.Never,
            CreateApplicationWithForms(
                "forms-app",
                "Formularsammlung",
                ("form-alpha", "Antrag Alpha"),
                ("form-beta", "Antrag Beta"),
                ("form-gamma", "Antrag Gamma")));
        var messageBus = new ClientMessageBus(NullLogger<ClientMessageBus>.Instance);
        var interactionSignals = new ClientMessageBusSpeechInteractionSignals(messageBus);
        var speechInputClient = new QueuedSpeechInputClient(SimulatedUserResponseDelay);
        var textToSpeechPlayer = new RecordingTextToSpeechPlayer();
        var dialog = FormSelectionDialogTestFactory.Create(
            new FormSelectionDialogTestSpeech(
                interactionSignals,
                speechInputClient,
                textToSpeechPlayer),
            new FixedFormsCatalogDataClient(catalog),
            new FormsCatalogIntentParser(new FormsCatalogIntentMatcher(), CatalogIntentParserFixtures.LanguageTargets, CatalogIntentParserFixtures.LanguageCatalog),
            new FormSelectionMatcher(),
            CreateGermanUserLanguageState());

        await fixture.EnqueueUtterancesAsync(speechInputClient, 1);
        speechInputClient.EnqueueTranscript("zwei", confidencePercent: 95);

        using var cts = new CancellationTokenSource(EndToEndTimeout);
        var result = await dialog.ExecuteAsync(
            "de",
            "forms-app",
            "form-ambiguity",
            Array.Empty<string>(),
            cts.Token);

        Assert.False(result.WasCancelled);
        Assert.Equal("form-beta", result.SelectedFormId);

        var spoken = textToSpeechPlayer.Calls.Select(call => call.Text).ToArray();
        var announcementIndex = FindIndex(spoken, "Diese Anwendung hat 3 Formulare. Sagen Sie alle Formulare für eine Liste.");
        var firstIndex = FindIndex(spoken, "Nummer 1: Antrag Alpha.", announcementIndex + 1);
        var secondIndex = FindIndex(spoken, "Nummer 2: Antrag Beta.", firstIndex + 1);
        var thirdIndex = FindIndex(spoken, "Nummer 3: Antrag Gamma.", secondIndex + 1);
        var selectPromptIndex = FindIndex(spoken, "Sagen Sie die Nummer, den Namen oder „abbrechen“.", thirdIndex + 1);
        var launchIndex = FindIndex(spoken, "Starte Antrag Beta.", selectPromptIndex + 1);

        Assert.True(announcementIndex >= 0, DescribeCalls(spoken));
        Assert.True(firstIndex > announcementIndex, DescribeCalls(spoken));
        Assert.True(secondIndex > firstIndex, DescribeCalls(spoken));
        Assert.True(thirdIndex > secondIndex, DescribeCalls(spoken));
        Assert.True(selectPromptIndex > thirdIndex, DescribeCalls(spoken));
        Assert.True(launchIndex > selectPromptIndex, DescribeCalls(spoken));
        Assert.DoesNotContain(
            spoken[..launchIndex],
            text => text.Contains("Ist das richtig", StringComparison.Ordinal)
                || text.StartsWith("Starte ", StringComparison.Ordinal));
    }
}
