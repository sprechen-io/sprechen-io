using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.VoiceAssistant.Behavior.Tests.Dialogs.SpeechAssistant;

[Collection(SpeechAssistantEndToEndTestCollection.Name)]
public sealed class SpeechAssistantFormSelectionConfirmEndToEndTests
{
    private static readonly TimeSpan EndToEndTimeout = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan SimulatedUserResponseDelay = TimeSpan.FromMilliseconds(50);

    [Fact]
    public async Task Workflow_MultiFormConfirmNoThenYes_RepeatsSelection()
    {
        var fixture = new SpeechAssistantEndToEndFixture();
        var speechInputClient = new QueuedSpeechInputClient(SimulatedUserResponseDelay);
        var textToSpeechPlayer = new RecordingTextToSpeechPlayer();
        var userLanguageState = new UserLanguageState();
        userLanguageState.SetSelectedIsoCode("de");

        // Die Zustimmung zur Sprache wird vor den Eingaben für die Formularauswahl eingereiht.
        await fixture.EnqueueKeptSessionEntryLanguageAsync(speechInputClient, userLanguageState);
        await fixture.EnqueueUtterancesAsync(speechInputClient, 6);
        speechInputClient.Queue.EnqueueTranscript("Okay bitte Anwendungskatalog öffnen");
        speechInputClient.Queue.EnqueueTranscript("eins", confidencePercent: 95);
        speechInputClient.Queue.EnqueueTranscript("nein");
        speechInputClient.Queue.EnqueueTranscript("zwei", confidencePercent: 95);
        speechInputClient.Queue.EnqueueTranscript("ja", confidencePercent: 95);
        speechInputClient.Queue.EnqueueTranscript("hallo welt");

        await using var assistant = MultiFormSelectionTestSetup.Create(
            fixture,
            userLanguageState,
            speechInputClient,
            textToSpeechPlayer,
            "de",
            ("form1", "Form Eins"),
            ("form2", "Form Zwei"));

        await assistant.StartAsync(CancellationToken.None);

        await fixture.WaitUntilAsync(
            () => textToSpeechPlayer.Calls.Any(call => call.Text == "hallo welt" && call.LanguageCode == "de"),
            EndToEndTimeout);

        Assert.Equal("de", userLanguageState.SelectedIsoCode);
        Assert.Equal(PolitenessLevel.Formal, userLanguageState.SelectedPolitenessLevel);
        Assert.DoesNotContain(textToSpeechPlayer.Calls, call => call.Text.StartsWith("ENTRY-COMMAND(", StringComparison.Ordinal));
        Assert.DoesNotContain(textToSpeechPlayer.Calls, call => call.Text.StartsWith("CONFIRM(", StringComparison.Ordinal));
        Assert.DoesNotContain(textToSpeechPlayer.Calls, call => call.Text.StartsWith("ASK-POLITENESS(", StringComparison.Ordinal));
        Assert.DoesNotContain(textToSpeechPlayer.Calls, call => call.Text.StartsWith("ASK-INTRO(", StringComparison.Ordinal));
        Assert.DoesNotContain(textToSpeechPlayer.Calls, call => call.Text.StartsWith("WAKE-PROMPT(", StringComparison.Ordinal));
        Assert.Contains(textToSpeechPlayer.Calls, call => call.Text.Contains("Form Eins", StringComparison.Ordinal) && call.Text.Contains("Ist das richtig", StringComparison.Ordinal));
        Assert.Contains(textToSpeechPlayer.Calls, call => call.Text.Contains("Form Zwei", StringComparison.Ordinal) && call.Text.Contains("Ist das richtig", StringComparison.Ordinal));

        // Die Bestätigungsaufnahme wird schon während der Ansage vorbereitet.
        // Auch dieser vorbereitete Aufruf muss den Modus ShortConfirmation erhalten.
        Assert.Contains(SpeechCaptureMode.ShortConfirmation, speechInputClient.RecordModes);

        Assert.Contains(SpeechCaptureMode.Listening, speechInputClient.RecordModes);
    }
}
