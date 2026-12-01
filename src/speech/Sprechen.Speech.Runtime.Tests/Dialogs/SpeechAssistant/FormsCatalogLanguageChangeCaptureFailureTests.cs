using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormsCatalogLanguageChangeTestInput;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormsCatalogLanguageChangeTestTurn;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormsCatalogLanguageChangeTestWorkflow;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(FormsCatalogLanguageChangeTestCollection.Name)]
public sealed class FormsCatalogLanguageChangeCaptureFailureTests
{
    [Fact]
    public async Task HandleAsync_WhenMaxRetriesIsZero_FirstCaptureFailureIsTerminal()
    {
        var speechClient = new ScriptedSpeechInputClient();
        var handler = new FormsCatalogDialogLanguageChangeHandler(
            CreateSpeechTurnRunner(speechClient, new RecordingTextToSpeechPlayer()),
            CreateIntentParser(),
            CreateLanguageChangeWorkflow(),
            new RecordingSpeechAssistantTrace());
        var context = CreateTurnContext(maxRetries: 0);
        await EnqueueCaptureFailureAsync(speechClient);

        var result = await handler.HandleAsync(context, "englisch", CancellationToken.None);

        Assert.Equal(SelectionDialogPhase.Completed, result.NextPhase);
        Assert.Equal(SelectionDialogCompletionReason.CaptureFaultBudgetExhausted, result.CompletionReason);
        Assert.Equal(1, speechClient.RecordCallCount);
    }

    [Fact]
    public async Task HandleAsync_WhenCaptureFailureBudgetIsExhausted_ReturnsModeledCaptureFailureAttribution()
    {
        var speechClient = new ScriptedSpeechInputClient();
        var textToSpeechPlayer = new RecordingTextToSpeechPlayer();
        var trace = new RecordingSpeechAssistantTrace();
        var workflow = CreateLanguageChangeWorkflow();
        var handler = new FormsCatalogDialogLanguageChangeHandler(
            CreateSpeechTurnRunner(speechClient, textToSpeechPlayer),
            CreateIntentParser(),
            workflow,
            trace);
        var context = CreateTurnContext(maxRetries: 2);

        await EnqueueCaptureFailureAsync(speechClient);
        await EnqueueCaptureFailureAsync(speechClient);
        await EnqueueCaptureFailureAsync(speechClient);

        var result = await handler.HandleAsync(context, "englisch", CancellationToken.None);

        Assert.Equal(SelectionDialogPhase.Completed, result.NextPhase);
        Assert.Equal(
            SelectionDialogCompletionReason.CaptureFaultBudgetExhausted,
            result.CompletionReason);
        Assert.Equal(
            SelectionDialogCandidateTransitionKind.TerminalClearance,
            result.CandidateTransition.Kind);
        Assert.Equal(CaptureFailedTerminalText, result.SpokenPrompt?.Text);
        Assert.Equal(2, speechClient.RecordCallCount);
        Assert.Equal(2, trace.Entries.Count);
    }

    [Theory]
    [InlineData("nein")]
    [InlineData("vielleicht")]
    public async Task HandleAsync_WithNegativeOrUnrecognizedConfirmation_DoesNotAttributeCaptureFailure(
        string transcript)
    {
        var speechClient = new ScriptedSpeechInputClient();
        var textToSpeechPlayer = new RecordingTextToSpeechPlayer();
        var trace = new RecordingSpeechAssistantTrace();
        var handler = new FormsCatalogDialogLanguageChangeHandler(
            CreateSpeechTurnRunner(speechClient, textToSpeechPlayer),
            CreateIntentParser(),
            CreateLanguageChangeWorkflow(),
            trace);
        var context = CreateTurnContext(maxRetries: 1);

        await EnqueueTranscriptAsync(speechClient, transcript);

        var result = await handler.HandleAsync(context, "englisch", CancellationToken.None);

        Assert.Equal(SelectionDialogPhase.Listening, result.NextPhase);
        Assert.Null(result.CompletionReason);
        Assert.Equal(
            SelectionDialogCandidateTransitionKind.Preservation,
            result.CandidateTransition.Kind);
        Assert.NotNull(result.SpokenPrompt);
        Assert.DoesNotContain(
            CaptureFailedTerminalText,
            result.SpokenPrompt!.Text,
            StringComparison.Ordinal);
        Assert.Empty(trace.Entries);
    }
}
