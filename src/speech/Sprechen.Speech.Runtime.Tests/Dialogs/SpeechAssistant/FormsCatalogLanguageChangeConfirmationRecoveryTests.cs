using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormsCatalogLanguageChangeTestInput;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormsCatalogLanguageChangeTestTurn;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormsCatalogLanguageChangeTestWorkflow;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(FormsCatalogLanguageChangeTestCollection.Name)]
public sealed class FormsCatalogLanguageChangeConfirmationRecoveryTests
{
    [Fact]
    public async Task ConfirmAsync_WhenSilencePrecedesAnUnrecognizedAnswer_DoesNotConsumeRecognizedFailureBudget()
    {
        var speechClient = new ScriptedSpeechInputClient();
        var textToSpeechPlayer = new RecordingTextToSpeechPlayer();
        var runner = CreateConfirmationRunner(speechClient, textToSpeechPlayer);
        var context = CreateTurnContext(maxRetries: 2);

        await EnqueueSilenceAsync(speechClient);
        await EnqueueTranscriptAsync(speechClient, "vielleicht");
        await EnqueueTranscriptAsync(speechClient, "ja");

        var result = await runner.ConfirmAsync(context, "en", CancellationToken.None);

        Assert.Equal(FormsCatalogLanguageChangeDecision.Confirmed, result);
        Assert.Equal(3, speechClient.RecordCallCount);
        Assert.Equal(2, speechClient.SpeechToTextCallCount);
    }

    [Fact]
    public async Task ConfirmAsync_WhenSilenceSeparatesCaptureFailures_PreservesConsecutiveCaptureFailureBudget()
    {
        var speechClient = new ScriptedSpeechInputClient();
        var textToSpeechPlayer = new RecordingTextToSpeechPlayer();
        var trace = new RecordingSpeechAssistantTrace();
        var runner = CreateConfirmationRunner(speechClient, textToSpeechPlayer, trace);
        var context = CreateTurnContext(maxRetries: 2);

        await EnqueueCaptureFailureAsync(speechClient);
        await EnqueueSilenceAsync(speechClient);
        await EnqueueCaptureFailureAsync(speechClient);
        await EnqueueCaptureFailureAsync(speechClient);

        var result = await runner.ConfirmAsync(context, "en", CancellationToken.None);

        // Stille ist weder technischer Fehler noch brauchbare Antwort und setzt die Folge technischer Fehler nicht zurück.
        Assert.Equal(FormsCatalogLanguageChangeDecision.CaptureFaultBudgetExhausted, result);
        Assert.Equal(3, speechClient.RecordCallCount);
        Assert.Equal(0, speechClient.SpeechToTextCallCount);
        Assert.Equal(2, trace.Entries.Count);
    }

    [Fact]
    public async Task ConfirmAsync_WithHelpAndRepeat_PreservesConfirmationStageAndFailureBudget()
    {
        var speechClient = new ScriptedSpeechInputClient();
        var textToSpeechPlayer = new RecordingTextToSpeechPlayer();
        var workflow = CreateLanguageChangeWorkflow();
        var runner = CreateConfirmationRunner(speechClient, textToSpeechPlayer, workflow: workflow);
        var context = CreateTurnContext(maxRetries: 2);
        var expectedConfirmationPrompt = workflow.GetConfirmationPrompt("en", "English");

        await EnqueueTranscriptAsync(speechClient, "vielleicht");
        await EnqueueTranscriptAsync(speechClient, "hilfe");
        await EnqueueTranscriptAsync(speechClient, "wiederholen");
        await EnqueueTranscriptAsync(speechClient, "ja");

        var result = await runner.ConfirmAsync(context, "en", CancellationToken.None);

        // Hilfe und Wiederholen verbrauchen keinen weiteren Antwortversuch und erhalten das ausstehende Sprachziel.
        Assert.Equal(FormsCatalogLanguageChangeDecision.Confirmed, result);
        Assert.Equal(4, speechClient.RecordCallCount);
        Assert.Equal(4, speechClient.SpeechToTextCallCount);
        Assert.Equal(5, textToSpeechPlayer.Calls.Count);
        var spokenCalls = textToSpeechPlayer.Calls.ToArray();
        Assert.Equal(expectedConfirmationPrompt, spokenCalls[0].Text);
        Assert.Equal(expectedConfirmationPrompt, spokenCalls[1].Text);
        Assert.Equal(expectedConfirmationPrompt, spokenCalls[2].Text);
        Assert.Contains(
            ConfirmationRepeatText,
            spokenCalls[3].Text,
            StringComparison.OrdinalIgnoreCase);
        Assert.Equal(expectedConfirmationPrompt, spokenCalls[4].Text);
        Assert.All(
            speechClient.RecordModes,
            mode => Assert.Equal(SpeechCaptureMode.ShortConfirmation, mode));
    }
}
