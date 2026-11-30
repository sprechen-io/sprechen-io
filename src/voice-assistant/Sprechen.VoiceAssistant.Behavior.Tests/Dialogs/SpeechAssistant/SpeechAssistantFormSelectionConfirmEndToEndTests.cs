using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.VoiceAssistant.Behavior.Tests.Dialogs.SpeechAssistant;

[Collection(SpeechAssistantEndToEndTestCollection.Name)]
public sealed class SpeechAssistantFormSelectionConfirmEndToEndTests
{
    [Fact]
    public async Task Workflow_MultiFormConfirmNoThenYes_RepeatsSelection()
    {
        var fixture = new SpeechAssistantEndToEndFixture();
        var setup = new MultiFormSelectionTestSetup(fixture, "de");
        await setup.EnqueueSessionEntryAndUtterancesAsync(
            6,
            ("Okay bitte Anwendungskatalog öffnen", null),
            ("eins", 95),
            ("nein", null),
            ("zwei", 95),
            ("ja", 95),
            ("hallo welt", null));

        await using var assistant = setup.CreateAssistant(("form1", "Form Eins"), ("form2", "Form Zwei"));
        await assistant.StartAsync(CancellationToken.None);
        await setup.WaitForEchoAsync("hallo welt");

        var textToSpeechPlayer = setup.TextToSpeechPlayer;
        var speechInputClient = setup.SpeechInputClient;

        Assert.Equal("de", setup.UserLanguageState.SelectedIsoCode);
        Assert.Equal(PolitenessLevel.Formal, setup.UserLanguageState.SelectedPolitenessLevel);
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
