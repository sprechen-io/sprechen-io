using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormsCatalogLanguageChangeTestInput;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormsCatalogLanguageChangeTestTurn;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormsCatalogLanguageChangeTestWorkflow;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(FormsCatalogLanguageChangeTestCollection.Name)]
public sealed class FormsCatalogLanguageChangeTargetStageTests
{
    [Fact]
    public async Task HandleAsync_WhenLanguageTargetIsMissing_OffersSupportedLanguagesAndKeepsTargetStage()
    {
        var speechClient = new ScriptedSpeechInputClient();
        var workflow = CreateLanguageChangeWorkflow();
        var handler = new FormsCatalogDialogLanguageChangeHandler(
            CreateSpeechTurnRunner(speechClient, new RecordingTextToSpeechPlayer()),
            CreateIntentParser(),
            workflow,
            new RecordingSpeechAssistantTrace());
        var context = CreateTurnContext(maxRetries: 1);
        var supportedLanguages = workflow.FormatSupportedLanguages(
            context.PromptContext.SupportedLanguages,
            context.IsoCode);
        var expectedPrompt = FormDialogFlowPromptTextResolver.GetMissingArgumentPrompt(
            context.IsoCode,
            supportedLanguages,
            context.PolitenessLevel);

        var result = await handler.HandleAsync(context, rawLanguageTarget: null, CancellationToken.None);

        Assert.Equal(SelectionDialogPhase.Listening, result.NextPhase);
        Assert.True(result.ExpectsLanguageTarget);
        Assert.Equal(SelectionDialogCandidateTransitionKind.Preservation, result.CandidateTransition.Kind);
        Assert.Equal(expectedPrompt, result.SpokenPrompt?.Text);
        Assert.Empty(speechClient.RecordModes);
    }

    [Fact]
    public async Task HandleAsync_WhenListIsRequestedDuringLanguageConfirmation_PreservesTargetUntilConfirmed()
    {
        var speechClient = new ScriptedSpeechInputClient();
        var textToSpeechPlayer = new RecordingTextToSpeechPlayer();
        var languageSelectionWriter = new Mock<IUserLanguageSelectionWriter>(MockBehavior.Strict);
        languageSelectionWriter
            .Setup(writer => writer.SaveSelectedLanguageAsync("en", It.IsAny<CancellationToken>()))
            .Returns(ValueTask.FromResult(new UserLanguageSettings("en", PolitenessLevel.Formal)));
        var workflow = CreateLanguageChangeWorkflow(languageSelectionWriter.Object);
        var handler = new FormsCatalogDialogLanguageChangeHandler(
            CreateSpeechTurnRunner(speechClient, textToSpeechPlayer),
            CreateIntentParser(),
            workflow,
            new RecordingSpeechAssistantTrace());
        var context = CreateTurnContext(maxRetries: 2);
        await EnqueueTranscriptAsync(speechClient, "alle anwendungen");
        await EnqueueTranscriptAsync(speechClient, "ja");

        var result = await handler.HandleAsync(context, "englisch", CancellationToken.None);

        var expectedConfirmationPrompt = workflow.GetConfirmationPrompt("en", "English");
        var spokenCalls = textToSpeechPlayer.Calls.ToArray();
        Assert.Equal(SelectionDialogPhase.Completed, result.NextPhase);
        Assert.Equal(SelectionDialogCompletionReason.RestartRequested, result.CompletionReason);
        Assert.Equal("en", result.RestartIsoCode);
        Assert.Equal(SelectionDialogCandidateTransitionKind.TerminalClearance, result.CandidateTransition.Kind);
        Assert.Null(result.SpokenPrompt);
        Assert.Equal(5, spokenCalls.Length);
        Assert.Equal(expectedConfirmationPrompt, spokenCalls[0].Text);
        Assert.Contains(spokenCalls, call => call.Text.Contains("Alpha", StringComparison.Ordinal));
        Assert.Contains(spokenCalls, call => call.Text.Contains("Beta", StringComparison.Ordinal));
        Assert.Equal(expectedConfirmationPrompt, spokenCalls[^1].Text);
        languageSelectionWriter.Verify(
            writer => writer.SaveSelectedLanguageAsync("en", It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
