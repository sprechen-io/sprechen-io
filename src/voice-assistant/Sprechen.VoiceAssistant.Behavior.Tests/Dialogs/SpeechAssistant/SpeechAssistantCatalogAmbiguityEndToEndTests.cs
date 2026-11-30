using Microsoft.Extensions.Logging.Abstractions;
using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Behavior.Tests.Dialogs.SpeechAssistant.SpeechAssistantCatalogAmbiguityTestCatalog;
using static Sprechen.VoiceAssistant.Behavior.Tests.Dialogs.SpeechAssistant.SpeechAssistantCatalogAmbiguityTestInteraction;

namespace Sprechen.VoiceAssistant.Behavior.Tests.Dialogs.SpeechAssistant;

/// <summary>
/// Prüft stabile Anwendungsnummern beim Auflisten und Beschreiben mehrdeutiger Treffer.
/// </summary>
[Collection(SpeechAssistantEndToEndTestCollection.Name)]
public sealed class SpeechAssistantCatalogAmbiguityEndToEndTests
{
    [Fact]
    public async Task CatalogDialog_SixAmbiguousApplications_RefinesSilentlyUntilExplicitListWithOriginalNumbers()
    {
        var fixture = new SpeechAssistantEndToEndFixture();
        var catalog = CreateCatalog(
            ConfirmationPolicy.Always,
            CreateApplication("team-alpha", "Alpha Team"),
            CreateApplication("other-bravo", "Bravo Team"),
            CreateApplication("team-charlie", "Charlie Team"),
            CreateApplication("other-delta", "Delta Team"),
            CreateApplication("team-echo", "Echo Team"),
            CreateApplication("team-foxtrot", "Foxtrot Team"));
        var (dialog, speechInputClient, textToSpeechPlayer) = CreateCatalogDialog(catalog);

        await fixture.EnqueueUtterancesAsync(speechInputClient, 4);
        speechInputClient.EnqueueTranscript("Team", confidencePercent: 95);
        speechInputClient.EnqueueTranscript("alle Anwendungen", confidencePercent: 95);
        speechInputClient.EnqueueTranscript("fuenf", confidencePercent: 95);
        speechInputClient.EnqueueTranscript("ja", confidencePercent: 95);

        using var cts = new CancellationTokenSource(EndToEndTimeout);
        var result = await dialog.ExecuteAsync("de", "ambiguity-four", cts.Token);

        Assert.False(result.WasCancelled);
        Assert.Equal("team-echo", result.SelectedApplicationId);

        var spoken = textToSpeechPlayer.Calls.Select(call => call.Text).ToArray();
        var refineIndex = FindIndex(spoken, "Ich habe 6 passende Anwendungen gefunden. Nennen Sie einen genaueren Teil des Namens, sagen Sie „alle Anwendungen“ für die vollständige Liste oder „abbrechen“.");
        var listIntroIndex = FindIndex(spoken, "Verfügbare Anwendungen: 6.", refineIndex + 1);
        var firstIndex = FindIndex(spoken, "Nummer 1: Alpha Team.", listIntroIndex + 1);
        var thirdIndex = FindIndex(spoken, "Nummer 3: Charlie Team.", firstIndex + 1);
        var fifthIndex = FindIndex(spoken, "Nummer 5: Echo Team.", thirdIndex + 1);
        var sixthIndex = FindIndex(spoken, "Nummer 6: Foxtrot Team.", fifthIndex + 1);
        var selectPromptIndex = FindIndex(spoken, ListSelectPrompt, sixthIndex + 1);
        var confirmationIndex = FindIndex(spoken, "Echo Team. Ist das richtig?", selectPromptIndex + 1);
        var launchIndex = FindIndex(spoken, "Starte Echo Team.", confirmationIndex + 1);

        Assert.True(refineIndex >= 0, DescribeCalls(spoken));
        Assert.True(listIntroIndex > refineIndex, DescribeCalls(spoken));
        Assert.DoesNotContain(
            spoken[(refineIndex + 1)..listIntroIndex],
            text => text.Contains("Alpha Team", StringComparison.Ordinal)
                || text.Contains("Charlie Team", StringComparison.Ordinal)
                || text.Contains("Echo Team", StringComparison.Ordinal)
                || text.Contains("Foxtrot Team", StringComparison.Ordinal));
        Assert.True(firstIndex > listIntroIndex, DescribeCalls(spoken));
        Assert.True(thirdIndex > firstIndex, DescribeCalls(spoken));
        Assert.True(fifthIndex > thirdIndex, DescribeCalls(spoken));
        Assert.True(sixthIndex > fifthIndex, DescribeCalls(spoken));
        Assert.True(selectPromptIndex > sixthIndex, DescribeCalls(spoken));
        Assert.True(confirmationIndex > selectPromptIndex, DescribeCalls(spoken));
        Assert.True(launchIndex > confirmationIndex, DescribeCalls(spoken));
    }

    [Fact]
    public async Task CatalogDialog_DuplicateExactDisplayNames_RemainsAmbiguousUntilStableNumberSelection()
    {
        var fixture = new SpeechAssistantEndToEndFixture();
        var catalog = CreateCatalog(
            ConfirmationPolicy.Always,
            CreateApplication("duplicate-alpha", "Gemeinsam"),
            CreateApplication("duplicate-beta", "Gemeinsam"),
            CreateApplication("duplicate-gamma", "Gemeinsam"));
        var (dialog, speechInputClient, textToSpeechPlayer) = CreateCatalogDialog(catalog);

        await fixture.EnqueueUtterancesAsync(speechInputClient, 3);
        speechInputClient.EnqueueTranscript("Gemeinsam", confidencePercent: 95);
        speechInputClient.EnqueueTranscript("drei", confidencePercent: 95);
        speechInputClient.EnqueueTranscript("ja", confidencePercent: 95);

        using var cts = new CancellationTokenSource(EndToEndTimeout);
        var result = await dialog.ExecuteAsync("de", "ambiguity-duplicate", cts.Token);

        Assert.False(result.WasCancelled);
        Assert.Equal("duplicate-gamma", result.SelectedApplicationId);

        var spoken = textToSpeechPlayer.Calls.Select(call => call.Text).ToArray();
        var ambiguityIndex = FindIndex(spoken, "Ich habe 3 passende Anwendungen gefunden.");
        var firstIndex = FindIndex(spoken, "Nummer 1: Gemeinsam.", ambiguityIndex + 1);
        var secondIndex = FindIndex(spoken, "Nummer 2: Gemeinsam.", firstIndex + 1);
        var thirdIndex = FindIndex(spoken, "Nummer 3: Gemeinsam.", secondIndex + 1);
        var confirmationIndex = FindIndex(spoken, "Gemeinsam. Ist das richtig?", thirdIndex + 1);
        var launchIndex = FindIndex(spoken, "Starte Gemeinsam.", confirmationIndex + 1);

        Assert.True(ambiguityIndex >= 0, DescribeCalls(spoken));
        Assert.True(firstIndex > ambiguityIndex, DescribeCalls(spoken));
        Assert.True(secondIndex > firstIndex, DescribeCalls(spoken));
        Assert.True(thirdIndex > secondIndex, DescribeCalls(spoken));
        Assert.True(confirmationIndex > thirdIndex, DescribeCalls(spoken));
        Assert.True(launchIndex > confirmationIndex, DescribeCalls(spoken));
        Assert.DoesNotContain(
            spoken[(ambiguityIndex + 1)..confirmationIndex],
            text => text.Contains("Ist das richtig", StringComparison.Ordinal));
    }

    [Fact]
    public async Task CatalogDialog_AmbiguousDescribeNumber_SpeaksDescriptionWithoutLaunchingAndResetsSelection()
    {
        var fixture = new SpeechAssistantEndToEndFixture();
        var catalog = CreateCatalog(
            ConfirmationPolicy.Never,
            CreateApplication("reise-alpha", "Reise Alpha"),
            CreateApplication("reise-beta", "Reise Beta"),
            CreateApplication("reise-gamma", "Reise Gamma"),
            CreateApplication("werkzeuge", "Werkzeuge"));
        var (dialog, speechInputClient, textToSpeechPlayer) = CreateCatalogDialog(catalog);

        await fixture.EnqueueUtterancesAsync(speechInputClient, 3);
        speechInputClient.EnqueueTranscript("beschreibe Reise", confidencePercent: 95);
        speechInputClient.EnqueueTranscript("zwei", confidencePercent: 95);
        speechInputClient.EnqueueTranscript("vier", confidencePercent: 95);

        using var cts = new CancellationTokenSource(EndToEndTimeout);
        var result = await dialog.ExecuteAsync("de", "ambiguity-describe", cts.Token);

        Assert.False(result.WasCancelled);
        Assert.Equal("werkzeuge", result.SelectedApplicationId);

        var spoken = textToSpeechPlayer.Calls.Select(call => call.Text).ToArray();
        var ambiguityIndex = FindIndex(spoken, "Ich habe 3 passende Anwendungen gefunden.");
        var firstIndex = FindIndex(spoken, "Nummer 1: Reise Alpha.", ambiguityIndex + 1);
        var secondIndex = FindIndex(spoken, "Nummer 2: Reise Beta.", firstIndex + 1);
        var thirdIndex = FindIndex(spoken, "Nummer 3: Reise Gamma.", secondIndex + 1);
        var descriptionIndex = FindIndex(spoken, "Beschreibung für Reise Beta", thirdIndex + 1);
        var laterLaunchIndex = FindIndex(spoken, "Starte Werkzeuge.", descriptionIndex + 1);

        Assert.True(ambiguityIndex >= 0, DescribeCalls(spoken));
        Assert.True(firstIndex > ambiguityIndex, DescribeCalls(spoken));
        Assert.True(secondIndex > firstIndex, DescribeCalls(spoken));
        Assert.True(thirdIndex > secondIndex, DescribeCalls(spoken));
        Assert.True(descriptionIndex > thirdIndex, DescribeCalls(spoken));
        Assert.True(laterLaunchIndex > descriptionIndex, DescribeCalls(spoken));
        Assert.DoesNotContain(spoken, text => text == "Starte Reise Beta.");
        Assert.DoesNotContain(
            spoken[(descriptionIndex + 1)..laterLaunchIndex],
            text => text.Contains("Ist das richtig", StringComparison.Ordinal));
    }

    private static (FormsCatalogDialog Dialog, QueuedSpeechInputClient SpeechInputClient, RecordingTextToSpeechPlayer TextToSpeechPlayer)
        CreateCatalogDialog(FormsCatalog catalog)
    {
        var messageBus = new ClientMessageBus(NullLogger<ClientMessageBus>.Instance);
        var interactionSignals = new ClientMessageBusSpeechInteractionSignals(messageBus);
        var speechInputClient = new QueuedSpeechInputClient(SimulatedUserResponseDelay);
        var textToSpeechPlayer = new RecordingTextToSpeechPlayer();
        var dialog = FormsCatalogDialogTestFactory.Create(
            interactionSignals,
            speechInputClient,
            textToSpeechPlayer,
            new FixedFormsCatalogDataClient(catalog),
            new FormsCatalogIntentParser(new FormsCatalogIntentMatcher(), CatalogIntentParserFixtures.LanguageTargets, CatalogIntentParserFixtures.LanguageCatalog),
            CreateGermanUserLanguageState());

        return (dialog, speechInputClient, textToSpeechPlayer);
    }
}
