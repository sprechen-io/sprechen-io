using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.VoiceAssistant.Behavior.Tests.Dialogs.SpeechAssistant;

[Collection(SpeechAssistantEndToEndTestCollection.Name)]
public sealed class SpeechAssistantFormSelectionLanguageSwitchEndToEndTests
{
    private static readonly TimeSpan EndToEndTimeout = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan SimulatedUserResponseDelay = TimeSpan.FromMilliseconds(50);

    [Fact]
    public async Task Workflow_SessionConfiguredEnglish_UsesEnglishFormSelectionPrompts()
    {
        var fixture = new SpeechAssistantEndToEndFixture();
        var speechInputClient = new QueuedSpeechInputClient(SimulatedUserResponseDelay);
        var textToSpeechPlayer = new RecordingTextToSpeechPlayer();
        var userLanguageState = new UserLanguageState();
        userLanguageState.SetSelectedIsoCode("en");
        userLanguageState.SetSelectedPolitenessLevel(PolitenessLevel.Formal);

        // Die Zustimmung zur Sprache wird vor den Eingaben für die Formularauswahl eingereiht.
        await fixture.EnqueueKeptSessionEntryLanguageAsync(speechInputClient, userLanguageState);
        await fixture.EnqueueUtterancesAsync(speechInputClient, 4);
        speechInputClient.Queue.EnqueueTranscript("Okay please open application catalog");
        speechInputClient.Queue.EnqueueTranscript("one", confidencePercent: 95);
        speechInputClient.Queue.EnqueueTranscript("yes", confidencePercent: 95);
        speechInputClient.Queue.EnqueueTranscript("hello world");

        await using var assistant = MultiFormSelectionTestSetup.Create(
            fixture,
            userLanguageState,
            speechInputClient,
            textToSpeechPlayer,
            "en",
            (FormId: "form1", DisplayName: "Form One"),
            (FormId: "form2", DisplayName: "Form Two"));

        await assistant.StartAsync(CancellationToken.None);

        await fixture.WaitUntilAsync(
            () => textToSpeechPlayer.Calls.Any(call => call.Text == "hello world" && call.LanguageCode == "en"),
            EndToEndTimeout);

        Assert.Equal("en", userLanguageState.SelectedIsoCode);
        Assert.Equal(PolitenessLevel.Formal, userLanguageState.SelectedPolitenessLevel);
        Assert.DoesNotContain(textToSpeechPlayer.Calls, call => call.Text.StartsWith("ENTRY-COMMAND(", StringComparison.Ordinal));
        Assert.DoesNotContain(textToSpeechPlayer.Calls, call => call.Text.StartsWith("CHOOSE-LANGUAGE(", StringComparison.Ordinal));
        Assert.DoesNotContain(textToSpeechPlayer.Calls, call => call.Text.StartsWith("LANGUAGE-CHANGED(", StringComparison.Ordinal));
        Assert.DoesNotContain(textToSpeechPlayer.Calls, call => call.Text.StartsWith("ASK-POLITENESS(", StringComparison.Ordinal));
        Assert.DoesNotContain(textToSpeechPlayer.Calls, call => call.Text.StartsWith("ASK-INTRO(", StringComparison.Ordinal));
        Assert.DoesNotContain(textToSpeechPlayer.Calls, call => call.Text.StartsWith("WAKE-PROMPT(", StringComparison.Ordinal));
        Assert.DoesNotContain(textToSpeechPlayer.Calls, call => call.Text.StartsWith("CONFIRM(", StringComparison.Ordinal));
        Assert.DoesNotContain(textToSpeechPlayer.Calls, call => call.Text.StartsWith("DONE(", StringComparison.Ordinal));
        Assert.Contains(textToSpeechPlayer.Calls, call => call.LanguageCode == "en" && call.Text.Contains("This application has", StringComparison.Ordinal));
        Assert.Contains(textToSpeechPlayer.Calls, call => call.LanguageCode == "en" && call.Text.Contains("Is that correct", StringComparison.Ordinal));
    }
}

