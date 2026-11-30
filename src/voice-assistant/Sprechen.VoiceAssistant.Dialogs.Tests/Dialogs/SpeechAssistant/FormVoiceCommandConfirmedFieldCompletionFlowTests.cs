using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.VoiceAssistant.Prompting.Dialogs.SpeechAssistant;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandConfirmedFieldCompletionClosingFixture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandConfirmedFieldCompletionFeedbackFixture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandConfirmedFieldCompletionTurnFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormVoiceCommandConfirmedFieldCompletionTestCollection.Name)]
public sealed class FormVoiceCommandConfirmedFieldCompletionFlowTests
{
    [Fact]
    public async Task AutoAdvanceOn_Commit_SpeaksCommitAccepted_AndPlaysValidationSuccess()
    {
        // Prüft den gemeinsamen Abschlussaufruf bei standardmäßig aktivem
        // Weiterrücken. Die vorgelagerte Zuordnung verschiedener Antworten wird hier nicht geprüft.
        var submissionService = new Mock<IFormVoiceCommandSubmissionService>(MockBehavior.Strict);
        string? spokenText = null;
        var speechService = CreateSpeakingSpeechService(text => spokenText = text);
        var earconPlayer = CreateEarconPlayer();

        var field = CreateFieldSnapshot();
        var interpreter = new Mock<IFormDialogRuntime>(MockBehavior.Strict);
        interpreter.Setup(i => i.TryMoveFocusNextAsync()).ReturnsAsync(true);
        interpreter.Setup(i => i.GetFocusedFieldAsync()).ReturnsAsync(field);

        var flow = new FormVoiceCommandConfirmedFieldCompletionFlow(
                speechService.Object,
                earconPlayer.Object,
                CreateNoopClosingFlow());
        var turnContext = CreateTurnContext(new VoiceDialogSettings(), interpreter.Object, field, out _);

        var result = await flow.CompleteAsync(turnContext, CancellationToken.None);

        Assert.True(result.ShouldContinue);
        interpreter.Verify(i => i.TryMoveFocusNextAsync(), Times.Once);
        speechService.Verify(
            s => s.SpeakSafeAsync(It.IsAny<string>(), "de", It.IsAny<VoiceDialogSettings>(), It.IsAny<CancellationToken>()),
            Times.Once);
        Assert.Equal(FormDialogFlowPromptTextResolver.GetCommitAcceptedPrompt("de"), spokenText);
        Assert.NotEqual(FormDialogFlowPromptTextResolver.GetAutoAdvanceManualContinuationPrompt("de"), spokenText);
        earconPlayer.Verify(e => e.PlayAsync(EarconId.ValidationSuccess, It.IsAny<CancellationToken>()), Times.Once);
        submissionService.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task AutoAdvanceOn_CommitWithCommittedValueReadback_SpeaksAcknowledgmentThatNamesTheValue()
    {
        // Wird ein freigegebener Wert zum Vorlesen übergeben, soll die
        // Übernahmebestätigung diesen Wert nennen.
        var submissionService = new Mock<IFormVoiceCommandSubmissionService>(MockBehavior.Strict);
        string? spokenText = null;
        var speechService = CreateSpeakingSpeechService(text => spokenText = text);
        var earconPlayer = CreateEarconPlayer();

        var field = CreateFieldSnapshot();
        var interpreter = new Mock<IFormDialogRuntime>(MockBehavior.Strict);
        interpreter.Setup(i => i.TryMoveFocusNextAsync()).ReturnsAsync(true);
        interpreter.Setup(i => i.GetFocusedFieldAsync()).ReturnsAsync(field);

        var flow = new FormVoiceCommandConfirmedFieldCompletionFlow(
                speechService.Object,
                earconPlayer.Object,
                CreateNoopClosingFlow());
        var turnContext = CreateTurnContext(new VoiceDialogSettings(), interpreter.Object, field, out _);

        var committedValueReadback = new FormVoiceCommandUnderstoodValue(
            "E-Mail, SMS",
            IncludesValue: true,
            FormSpokenValueProjectionStatus.FullValue);
        var result = await flow.CompleteAsync(turnContext, committedValueReadback, CancellationToken.None);

        Assert.True(result.ShouldContinue);
        Assert.Equal(
            FormConfirmationPromptBuilder.GetCommitAcceptedNamingValuePrompt("de", field.Label, "E-Mail, SMS"),
            spokenText);
        Assert.Contains("E-Mail, SMS", spokenText!, StringComparison.Ordinal);
        Assert.NotEqual(FormDialogFlowPromptTextResolver.GetCommitAcceptedPrompt("de"), spokenText);
        earconPlayer.Verify(e => e.PlayAsync(EarconId.ValidationSuccess, It.IsAny<CancellationToken>()), Times.Once);
        submissionService.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task AutoAdvanceOn_CommitWithoutValueReadback_SpeaksThePlainAcknowledgment()
    {
        // Ohne übergebenen Wert zum Vorlesen genügt die allgemeine
        // Übernahmebestätigung. Vorangegangene Ansagen werden hier nicht geprüft.
        var submissionService = new Mock<IFormVoiceCommandSubmissionService>(MockBehavior.Strict);
        string? spokenText = null;
        var speechService = CreateSpeakingSpeechService(text => spokenText = text);
        var earconPlayer = CreateEarconPlayer();

        var field = CreateFieldSnapshot();
        var interpreter = new Mock<IFormDialogRuntime>(MockBehavior.Strict);
        interpreter.Setup(i => i.TryMoveFocusNextAsync()).ReturnsAsync(true);
        interpreter.Setup(i => i.GetFocusedFieldAsync()).ReturnsAsync(field);

        var flow = new FormVoiceCommandConfirmedFieldCompletionFlow(
                speechService.Object,
                earconPlayer.Object,
                CreateNoopClosingFlow());
        var turnContext = CreateTurnContext(new VoiceDialogSettings(), interpreter.Object, field, out _);

        var result = await flow.CompleteAsync(turnContext, FormVoiceCommandUnderstoodValue.WithoutValue, CancellationToken.None);

        Assert.True(result.ShouldContinue);
        Assert.Equal(FormDialogFlowPromptTextResolver.GetCommitAcceptedPrompt("de"), spokenText);
        submissionService.VerifyNoOtherCalls();
    }
}
