using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.Telemetry;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormVoiceCommandFieldTranscriptBranchTestCollection.Name)]
public sealed class FormVoiceCommandFieldTranscriptCaptureTests
{
    [Fact]
    public async Task CaptureAsync_WhenNoSpeechDetected_ReturnsCompletedCaptureFailure()
    {
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Loose);
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        CaptureTurnFixture.SetupVoiceCapture(speechService)
            .ThrowsAsync(new NoSpeechDetectedException());

        var owner = CreateCapture(telemetry.Object, speechService.Object);
        var turnContext = FormVoiceCommandFieldTranscriptBranchTestTurn.CreateAtFieldPrompt(telemetry.Object);

        var result = await owner.CaptureAsync(turnContext, InputMode.Voice, CancellationToken.None);

        Assert.True(result.HasFinalResult);
        Assert.True(result.FinalResult!.HasFinalResult);
        Assert.True(result.FinalResult.FinalResult!.ShouldContinue);
        // Der Dialog meldet den Fehlercode, ohne zusätzlich TrackNoSpeechDetected aufzurufen.
        // So bleibt die Zuordnung zum Auswertungsereignis beim Telemetriedienst.
        telemetry.Verify(t => t.TrackNoSpeechDetected(
            It.IsAny<EvaluationSession>(),
            It.IsAny<string>()), Times.Never);
        telemetry.Verify(t => t.TrackConstraintViolation(
            turnContext.Session,
            turnContext.Field.FieldId,
            FormVoiceCommandFieldErrorCodes.NoSpeechDetected,
            SeverityLevels.Warning,
            TelemetryErrorTriggers.SystemRecognition), Times.Once);
        speechService.VerifyAll();
    }

    [Fact]
    public async Task CaptureAsync_WhenTheRecognizerReturnedNothing_DoesNotCountItAsAParticipantWhoSaidNothing()
    {
        // RecognizedAsEmpty kennzeichnet ein leeres Erkennungsergebnis und darf nicht als fehlende Eingabe eingeordnet werden.
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Loose);
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        CaptureTurnFixture.SetupVoiceCapture(speechService)
            .ReturnsAsync(new SpeechCaptureResult(null, null) { RecognizedAsEmpty = true });

        var owner = CreateCapture(telemetry.Object, speechService.Object);
        var turnContext = FormVoiceCommandFieldTranscriptBranchTestTurn.CreateAtFieldPrompt(telemetry.Object);

        await owner.CaptureAsync(turnContext, InputMode.Voice, CancellationToken.None);

        telemetry.Verify(
            t => t.TrackNoSpeechDetected(It.IsAny<EvaluationSession>(), It.IsAny<string>()),
            Times.Never);
        telemetry.Verify(t => t.TrackConstraintViolation(
            turnContext.Session,
            turnContext.Field.FieldId,
            FormVoiceCommandFieldErrorCodes.RecognizedAsEmpty,
            SeverityLevels.Warning,
            TelemetryErrorTriggers.SystemRecognition), Times.Once);
        speechService.VerifyAll();
    }

    [Fact]
    public async Task CaptureAsync_WhenNothingWasSpokenAtAll_IsStillRecordedAsNoInput()
    {
        // Ohne RecognizedAsEmpty wird eine leere Antwort weiterhin als NoInput erfasst.
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Loose);
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        CaptureTurnFixture.SetupVoiceCapture(speechService)
            .ReturnsAsync(new SpeechCaptureResult(null, null));

        var owner = CreateCapture(telemetry.Object, speechService.Object);
        var turnContext = FormVoiceCommandFieldTranscriptBranchTestTurn.CreateAtFieldPrompt(telemetry.Object);

        await owner.CaptureAsync(turnContext, InputMode.Voice, CancellationToken.None);

        telemetry.Verify(t => t.TrackConstraintViolation(
            turnContext.Session,
            turnContext.Field.FieldId,
            FormVoiceCommandFieldErrorCodes.NoInput,
            SeverityLevels.Warning,
            TelemetryErrorTriggers.SystemRecognition), Times.Once);
    }

    [Fact]
    public async Task CaptureAsync_WhenCaptureWasInterrupted_DoesNotCountItAsAParticipantWhoSaidNothing()
    {
        // Eine unterbrochene Aufnahme erhält ihren eigenen Fehlercode und darf keinen zusätzlichen Eintrag für ausbleibende Sprache auslösen.
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Loose);
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        CaptureTurnFixture.SetupVoiceCapture(speechService)
            .ReturnsAsync(new SpeechCaptureResult(
                null,
                null,
                SpeechCaptureFailureCodes.CaptureInterrupted,
                true));

        var owner = CreateCapture(telemetry.Object, speechService.Object);
        var turnContext = FormVoiceCommandFieldTranscriptBranchTestTurn.CreateAtFieldPrompt(telemetry.Object);

        await owner.CaptureAsync(turnContext, InputMode.Voice, CancellationToken.None);

        telemetry.Verify(
            t => t.TrackNoSpeechDetected(It.IsAny<EvaluationSession>(), It.IsAny<string>()),
            Times.Never);
        telemetry.Verify(t => t.TrackConstraintViolation(
            turnContext.Session,
            turnContext.Field.FieldId,
            FormVoiceCommandFieldErrorCodes.CaptureInterrupted,
            SeverityLevels.Warning,
            TelemetryErrorTriggers.SystemRecognition), Times.Once);
        speechService.VerifyAll();
    }

    [Fact]
    public async Task CaptureAsync_WhenSilencePersistsAcrossManyTurns_AlwaysStaysFieldLocalNeverAborts()
    {
        // Sieben aufeinanderfolgende NoSpeechDetectedException-Ergebnisse dürfen hier weder absenden noch den Dialog beenden.
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Loose);
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        speechService.ForwardConfirmationCaptureToValueCapture();
        CaptureTurnFixture.SetupVoiceCapture(speechService)
            .ThrowsAsync(new NoSpeechDetectedException());

        var owner = CreateCapture(telemetry.Object, speechService.Object);
        var turnContext = FormVoiceCommandFieldTranscriptBranchTestTurn.CreateAtFieldPrompt(telemetry.Object);

        for (var turn = 0; turn < 7; turn++)
        {
            var result = await owner.CaptureAsync(turnContext, InputMode.Voice, CancellationToken.None);

            Assert.True(result.HasFinalResult);
            var handling = result.FinalResult!.FinalResult!;
            Assert.True(handling.ShouldContinue);
            Assert.False(handling.WasSubmitted);
            Assert.Null(handling.DialogResult);
        }
    }

    [Fact]
    public async Task CaptureAsync_WhenTranscriptIsUsable_DoesNotEmitNoSpeech()
    {
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Loose);
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        CaptureTurnFixture.SetupVoiceCapture(speechService)
            .ReturnsAsync(new SpeechCaptureResult("max mustermann", 90));

        var owner = CreateCapture(telemetry.Object, speechService.Object);
        var turnContext = FormVoiceCommandFieldTranscriptBranchTestTurn.CreateAtFieldPrompt(telemetry.Object);

        var result = await owner.CaptureAsync(turnContext, InputMode.Voice, CancellationToken.None);

        Assert.False(result.HasFinalResult);
        Assert.Equal("max mustermann", result.Transcript);
        telemetry.Verify(
            t => t.TrackNoSpeechDetected(It.IsAny<EvaluationSession>(), It.IsAny<string>()),
            Times.Never);
        speechService.VerifyAll();
    }

    private static FormVoiceCommandFieldTranscriptCapture CreateCapture(
        IEvaluationTelemetry telemetry,
        IFormVoiceCommandSpeechService speechService)
        => new(
            speechService,
            new FormVoiceCommandFieldErrorHandlingService(
                telemetry, speechService, new FormVoiceCommandSpokenOutputReplayBuffer(), new CaptureReplayPolicy()));
}
