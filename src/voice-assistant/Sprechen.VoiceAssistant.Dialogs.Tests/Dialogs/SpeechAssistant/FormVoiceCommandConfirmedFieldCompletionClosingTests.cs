using System.Collections.Immutable;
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
        var (closingFlow, closingSpeech, router, earconPlayer) = CreateClosingFlow("absenden");
        router
            .Setup(r => r.TryHandleAsync(
                It.Is<CommandId>(c => c.Value == "submit"),
                It.IsAny<FormVoiceCommandGlobalCommandContext>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(VoiceCommandDialogResult.Submitted(
                "app",
                "current",
                ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase)));

        var completionSpeech = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        var field = CreateFieldSnapshot();
        var interpreter = new Mock<IFormDialogRuntime>(MockBehavior.Strict);
        interpreter.Setup(i => i.TryMoveFocusNextAsync()).ReturnsAsync(false);
        // Der Abschlussdialog benötigt die Kennung des zuletzt bearbeiteten Felds.
        interpreter.Setup(i => i.GetFocusedFieldIdAsync()).ReturnsAsync(field.FieldId);
        interpreter.Setup(i => i.GetFocusedFieldAsync()).ReturnsAsync(field);

        var flow = new FormVoiceCommandConfirmedFieldCompletionFlow(
            completionSpeech.Object,
            earconPlayer.Object,
            closingFlow);
        var turnContext = CreateTurnContext(new VoiceDialogSettings(), interpreter.Object, field, out _);

        var result = await flow.CompleteAsync(turnContext, CancellationToken.None);

        Assert.Equal(EvaluationOutcome.Submitted, result.DialogResult?.Outcome);
        interpreter.Verify(i => i.TryMoveFocusNextAsync(), Times.Once);
        // Die Abschlussfrage muss an die Aufnahme übergeben werden.
        closingSpeech.Verify(
            s => s.CaptureTranscriptAsync(
                FormDialogFlowPromptTextResolver.GetFormClosingReviewPrompt("de", PolitenessLevel.Formal),
                "de",
                It.IsAny<FormVoiceCommandCaptureSettings>(),
                It.IsAny<Action>(),
                It.IsAny<SpeechCaptureTelemetryContext?>(),
                RecognitionProfile.Conversational,
                It.IsAny<SpeechKeyterms?>(),
                It.IsAny<CancellationToken>()),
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
        var (closingFlow, closingSpeech, router, earconPlayer) = CreateClosingFlow("absenden");
        router
            .Setup(r => r.TryHandleAsync(
                It.Is<CommandId>(c => c.Value == "submit"),
                It.IsAny<FormVoiceCommandGlobalCommandContext>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(VoiceCommandDialogResult.Submitted(
                "app",
                "current",
                ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase)));

        var completionSpeech = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        var field = CreateFieldSnapshot(label: "Kontaktkanäle");
        var interpreter = new Mock<IFormDialogRuntime>(MockBehavior.Strict);
        interpreter.Setup(i => i.TryMoveFocusNextAsync()).ReturnsAsync(false);
        interpreter.Setup(i => i.GetFocusedFieldIdAsync()).ReturnsAsync(field.FieldId);
        interpreter.Setup(i => i.GetFocusedFieldAsync()).ReturnsAsync(field);

        var flow = new FormVoiceCommandConfirmedFieldCompletionFlow(
            completionSpeech.Object,
            earconPlayer.Object,
            closingFlow);
        var turnContext = CreateTurnContext(new VoiceDialogSettings(), interpreter.Object, field, out _);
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
        closingSpeech.Verify(
            s => s.CaptureTranscriptAsync(
                string.Concat(expectedReadbackPrompt, " ", closingPrompt),
                "de",
                It.IsAny<FormVoiceCommandCaptureSettings>(),
                It.IsAny<Action>(),
                It.IsAny<SpeechCaptureTelemetryContext?>(),
                RecognitionProfile.Conversational,
                It.IsAny<SpeechKeyterms?>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
        closingSpeech.Verify(
            s => s.CaptureTranscriptAsync(
                closingPrompt,
                "de",
                It.IsAny<FormVoiceCommandCaptureSettings>(),
                It.IsAny<Action>(),
                It.IsAny<SpeechCaptureTelemetryContext?>(),
                RecognitionProfile.Conversational,
                It.IsAny<SpeechKeyterms?>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
        earconPlayer.Verify(e => e.PlayAsync(EarconId.FlowDone, It.IsAny<CancellationToken>()), Times.Never);
    }
}
