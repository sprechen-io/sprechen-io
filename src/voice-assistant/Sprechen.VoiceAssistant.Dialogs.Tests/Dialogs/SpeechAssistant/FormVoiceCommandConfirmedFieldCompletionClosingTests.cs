using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.Identifiers;
using Sprechen.VoiceAssistant.Prompting.Dialogs.SpeechAssistant;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandConfirmedFieldCompletionClosingFixture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandConfirmedFieldCompletionTurnFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormVoiceCommandConfirmedFieldCompletionTestCollection.Name)]
public sealed class FormVoiceCommandConfirmedFieldCompletionClosingTests
{
    [Fact]
    public async Task LastFieldComplete_DoesNotAutoSubmit_RunsClosingTurn_AndSubmitsOnlyOnExplicitSubmit()
    {
        // Nach dem letzten Feld den Abschlussdialog aufrufen. Die simulierte
        // Antwort Absenden wird an den Router übergeben; echte Speicherung
        // ist nicht Bestandteil dieses Tests.
        var (closingFlow, closingSpeech, router, earconPlayer) = CreateExplicitSubmitClosingFlow();

        var completionSpeech = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        var field = CreateFieldSnapshot();
        var interpreter = CreateLastFieldInterpreter(field);

        var (flow, turnContext, _) = CreateCompletionTurn(
            completionSpeech, earconPlayer, interpreter, field, closingFlow: closingFlow);

        var result = await flow.CompleteAsync(turnContext, CancellationToken.None);

        Assert.Equal(EvaluationOutcome.Submitted, result.DialogResult?.Outcome);
        interpreter.Verify(i => i.TryMoveFocusNextAsync(), Times.Once);
        // Die Abschlussfrage muss an die Aufnahme übergeben werden.
        VerifyClosingCapture(
            closingSpeech,
            FormDialogFlowPromptTextResolver.GetFormClosingReviewPrompt("de", PolitenessLevel.Formal),
            Times.Once);
        router.Verify(
            r => r.TryHandleAsync(It.Is<CommandId>(c => c.Value == "submit"), It.IsAny<FormVoiceCommandGlobalCommandContext>(), It.IsAny<CancellationToken>()),
            Times.Once);
        // Hier noch keinen endgültigen Abschlusston anfordern. Die dauerhafte
        // Annahme der Telemetrie wird im übergeordneten Sitzungsabschluss behandelt.
        earconPlayer.Verify(e => e.PlayAsync(EarconId.FlowDone, It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task LastFieldComplete_WithCommittedValueReadback_PrefixesFirstClosingOffer()
    {
        var (closingFlow, closingSpeech, _, earconPlayer) = CreateExplicitSubmitClosingFlow();

        var completionSpeech = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        var field = CreateFieldSnapshot(label: "Kontaktkanäle");
        var interpreter = CreateLastFieldInterpreter(field);

        var (flow, turnContext, _) = CreateCompletionTurn(
            completionSpeech, earconPlayer, interpreter, field, closingFlow: closingFlow);
        var committedValueReadback = new FormVoiceCommandUnderstoodValue(
            "E-Mail, SMS",
            IncludesValue: true,
            FormSpokenValueProjectionStatus.FullValue);
        var expectedReadbackPrompt = FormConfirmationPromptBuilder.GetCommitAcceptedNamingValuePrompt(
            "de",
            field.Label,
            "E-Mail, SMS");
        var closingPrompt = FormDialogFlowPromptTextResolver.GetFormClosingReviewPrompt("de", PolitenessLevel.Formal);

        var result = await flow.CompleteAsync(turnContext, committedValueReadback, CancellationToken.None);

        Assert.Equal(EvaluationOutcome.Submitted, result.DialogResult?.Outcome);
        VerifyClosingCapture(closingSpeech, string.Concat(expectedReadbackPrompt, " ", closingPrompt), Times.Once);
        VerifyClosingCapture(closingSpeech, closingPrompt, Times.Never);
        earconPlayer.Verify(e => e.PlayAsync(EarconId.FlowDone, It.IsAny<CancellationToken>()), Times.Never);
    }

    private static void VerifyClosingCapture(
        Mock<IFormVoiceCommandSpeechService> speech,
        string prompt,
        Func<Times> times)
    {
        speech.Verify(
            s => s.CaptureTranscriptAsync(
                prompt,
                "de",
                It.IsAny<FormVoiceCommandCaptureSettings>(),
                It.IsAny<Action>(),
                It.IsAny<SpeechCaptureTelemetryContext?>(),
                RecognitionProfile.Conversational,
                It.IsAny<SpeechKeyterms?>(),
                It.IsAny<CancellationToken>()),
            times);
    }
}
