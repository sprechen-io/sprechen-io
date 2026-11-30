using Microsoft.Extensions.Logging.Abstractions;
using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Behavior.Tests.Dialogs.SpeechAssistant.SpeechAssistantCatalogAmbiguityTestCatalog;
using static Sprechen.VoiceAssistant.Behavior.Tests.Dialogs.SpeechAssistant.SpeechAssistantCatalogAmbiguityTestInteraction;
using static Sprechen.VoiceAssistant.Behavior.Tests.Dialogs.SpeechAssistant.SpeechAssistantSpokenPrompts;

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
            CatalogIntentParserFixtures.CreateParser(),
            new FormSelectionMatcher(),
            CreateGermanUserLanguageState());

        await fixture.EnqueueUtterancesAsync(speechInputClient, 1);
        speechInputClient.Queue.EnqueueTranscript("zwei", confidencePercent: 95);

        using var cts = new CancellationTokenSource(EndToEndTimeout);
        var result = await dialog.ExecuteAsync(
            "de",
            "forms-app",
            "form-ambiguity",
            Array.Empty<string>(),
            cts.Token);

        Assert.False(result.WasCancelled);
        Assert.Equal("form-beta", result.SelectedFormId);

        var spoken = Snapshot(textToSpeechPlayer);
        var announcementIndex = FindIndex(spoken, "Diese Anwendung hat 3 Formulare. Sagen Sie alle Formulare für eine Liste.");
        var thirdIndex = AssertNumberedOptions(
            spoken,
            announcementIndex,
            "Nummer 1: Antrag Alpha.",
            "Nummer 2: Antrag Beta.",
            "Nummer 3: Antrag Gamma.");
        var selectPromptIndex = FindIndex(spoken, "Sagen Sie die Nummer, den Namen oder „abbrechen“.", thirdIndex + 1);
        var launchIndex = FindIndex(spoken, "Starte Antrag Beta.", selectPromptIndex + 1);

        Assert.True(selectPromptIndex > thirdIndex, DescribeCalls(spoken));
        Assert.True(launchIndex > selectPromptIndex, DescribeCalls(spoken));
        Assert.DoesNotContain(
            spoken[..launchIndex],
            text => text.Contains("Ist das richtig", StringComparison.Ordinal)
                || text.StartsWith("Starte ", StringComparison.Ordinal));
    }
}
