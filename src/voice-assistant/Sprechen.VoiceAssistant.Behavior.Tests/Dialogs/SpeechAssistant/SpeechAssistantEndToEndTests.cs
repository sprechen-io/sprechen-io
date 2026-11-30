using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.VoiceAssistant.Behavior.Tests.TestDoubles;

namespace Sprechen.VoiceAssistant.Behavior.Tests.Dialogs.SpeechAssistant;

[Collection(SpeechAssistantEndToEndTestCollection.Name)]
public sealed class SpeechAssistantEndToEndTests
{
    [Fact]
    public async Task Workflow_DefaultGermanSession_RunsVoiceCommandWithoutOnboardingPrompts()
    {
        var fixture = new SpeechAssistantEndToEndFixture();
        var session = new SpeechAssistantWakeSessionSetup(fixture, recordFeedback: true);
        var textToSpeechPlayer = session.TextToSpeechPlayer;
        var userLanguageState = session.UserLanguageState;
        await session.EnqueueSpeechAsync(
            2,
            ("Okay bitte Anwendungskatalog öffnen", null),
            ("hallo welt", null));

        await using var assistant = session.CreateAssistant(new FixedWakeWordProvider(["Okay"]));

        var readFeedback = session.ReadFeedback!;
        var feedbackCursor = fixture.GetFeedbackCursor(readFeedback);

        await session.StartAndWaitForLanguageAsync(assistant);
        await session.WaitForSpokenAsync("hallo welt", "Voice command did not complete in time.");

        Assert.Equal("de", userLanguageState.SelectedIsoCode);
        Assert.Equal(PolitenessLevel.Formal, userLanguageState.SelectedPolitenessLevel);
        await fixture.AssertFeedbackProducedAfterAsync(
            readFeedback,
            feedbackCursor,
            SpeechAssistantWakeSessionSetup.EndToEndTimeout,
            "default German session");

        var calls = textToSpeechPlayer.Calls.ToArray();
        Assert.DoesNotContain(calls, call => call.Text.StartsWith("ENTRY-COMMAND(", StringComparison.Ordinal));
        Assert.DoesNotContain(calls, call => call.Text.StartsWith("ASK-POLITENESS(", StringComparison.Ordinal));
        Assert.DoesNotContain(calls, call => call.Text.StartsWith("ASK-INTRO(", StringComparison.Ordinal));
        Assert.DoesNotContain(calls, call => call.Text.StartsWith("WAKE-PROMPT(", StringComparison.Ordinal));
        Assert.DoesNotContain(calls, call => call.Text.StartsWith("CHOOSE-LANGUAGE(", StringComparison.Ordinal));
        Assert.DoesNotContain(calls, call => call.Text.StartsWith("CONFIRM(", StringComparison.Ordinal));
        Assert.DoesNotContain(calls, call => call.Text.StartsWith("DONE(", StringComparison.Ordinal));

        var storedWakeWords = await session.VoiceSettings.GetWakeWordActivationFormsOverrideAsync(CancellationToken.None);
        Assert.Empty(storedWakeWords);
    }

    [Fact]
    public async Task Workflow_EnteringApplications_AnnouncesAllApplicationsBeforeUserLoadsOne()
    {
        var fixture = new SpeechAssistantEndToEndFixture();
        var session = new SpeechAssistantWakeSessionSetup(fixture);
        var textToSpeechPlayer = session.TextToSpeechPlayer;
        var userLanguageState = session.UserLanguageState;
        await session.EnqueueSpeechAsync(
            3,
            ("Okay bitte Anwendungskatalog öffnen", null),
            ("zwei", 95),
            ("hallo beta", null));

        var wakeWordProvider = new FixedWakeWordProvider(["Okay"]);

        var catalog = SpeechAssistantApplicationCatalogBuilder.CreateCatalog(
            new VoiceDialogSettings { ConfirmationPolicy = ConfirmationPolicy.Never },
            SpeechAssistantApplicationCatalogBuilder.CreateApplication("alpha", "Alpha"),
            SpeechAssistantApplicationCatalogBuilder.CreateApplication("beta", "Beta"));
        var applicationCatalogDialog = FormsCatalogDialogTestFactory.Create(
            session.InteractionSignals,
            session.SpeechInputClient,
            textToSpeechPlayer,
            new FixedFormsCatalogDataClient(catalog),
            CatalogIntentParserFixtures.CreateParser(),
            userLanguageState);

        await using var assistant = session.CreateAssistant(wakeWordProvider, applicationCatalogDialog);

        await assistant.StartAsync(CancellationToken.None);

        await session.WaitForSpokenAsync("hallo beta", "Application transition did not complete in time.");

        Assert.Equal("de", userLanguageState.SelectedIsoCode);
        Assert.Equal(PolitenessLevel.Formal, userLanguageState.SelectedPolitenessLevel);

        var calls = textToSpeechPlayer.Calls.ToArray();
        Assert.DoesNotContain(calls, call => call.Text.StartsWith("ASK-POLITENESS(", StringComparison.Ordinal));
        Assert.DoesNotContain(calls, call => call.Text.StartsWith("ASK-INTRO(", StringComparison.Ordinal));
        Assert.DoesNotContain(calls, call => call.Text.StartsWith("WAKE-PROMPT(", StringComparison.Ordinal));
        var firstInventoryItemIndex = Array.FindIndex(
            calls,
            call => call.LanguageCode == "de"
                && call.Text.Contains("Nummer 1", StringComparison.Ordinal)
                && call.Text.Contains("Alpha", StringComparison.Ordinal));
        var secondInventoryItemIndex = Array.FindIndex(
            calls,
            call => call.LanguageCode == "de"
                && call.Text.Contains("Nummer 2", StringComparison.Ordinal)
                && call.Text.Contains("Beta", StringComparison.Ordinal));
        var inventorySelectPromptIndex = Array.FindIndex(
            calls,
            call => call.LanguageCode == "de"
                && call.Text.Contains("Sagen Sie die Nummer oder den Namen", StringComparison.Ordinal));
        var launchIndex = Array.FindIndex(
            calls,
            call => call.LanguageCode == "de"
                && call.Text.Contains("Starte Beta", StringComparison.Ordinal));

        Assert.True(firstInventoryItemIndex >= 0, "Expected the segmented inventory prompt to announce the first application.");
        Assert.True(secondInventoryItemIndex > firstInventoryItemIndex, "Expected the segmented inventory prompt to announce the second application after the first.");
        Assert.True(inventorySelectPromptIndex > secondInventoryItemIndex, "Expected the segmented inventory prompt to end with the selection instruction.");
        Assert.True(launchIndex > inventorySelectPromptIndex, "Expected application launch after the segmented inventory prompt.");
        Assert.Contains(calls, call => call.Text == "hallo beta" && call.LanguageCode == "de");
    }
}
