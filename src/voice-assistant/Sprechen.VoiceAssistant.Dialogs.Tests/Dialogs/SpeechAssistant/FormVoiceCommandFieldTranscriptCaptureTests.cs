using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormVoiceCommandFieldTranscriptBranchTestCollection.Name)]
public sealed class FormVoiceCommandFieldTranscriptCaptureTests
{
    private readonly Mock<IEvaluationTelemetry> _telemetry = new(MockBehavior.Loose);
    private readonly Mock<IFormVoiceCommandSpeechService> _speechService = new(MockBehavior.Strict);

    [Fact]
    public async Task CaptureAsync_WhenNoSpeechDetected_ReturnsCompletedCaptureFailure()
    {
        CaptureTurnFixture.SetupVoiceCapture(_speechService)
            .ThrowsAsync(new NoSpeechDetectedException());

        var (owner, turnContext) = CreateCaptureTurn();

        var result = await owner.CaptureAsync(turnContext, InputMode.Voice, CancellationToken.None);

        Assert.True(result.HasFinalResult);
        Assert.True(result.FinalResult!.HasFinalResult);
        Assert.True(result.FinalResult.FinalResult!.ShouldContinue);
        // Der Dialog meldet den Fehlercode, ohne zusätzlich TrackNoSpeechDetected aufzurufen.
        // So bleibt die Zuordnung zum Auswertungsereignis beim Telemetriedienst.
        VerifyNoSpeechEventAbsent();
        _telemetry.VerifyFieldRecognitionWarning(turnContext, FormVoiceCommandFieldErrorCodes.NoSpeechDetected);
        _speechService.VerifyAll();
    }

    [Fact]
    public async Task CaptureAsync_WhenTheRecognizerReturnedNothing_DoesNotCountItAsAParticipantWhoSaidNothing()
    {
        // RecognizedAsEmpty kennzeichnet ein leeres Erkennungsergebnis und darf nicht als fehlende Eingabe eingeordnet werden.
        CaptureTurnFixture.SetupVoiceCapture(_speechService)
            .ReturnsAsync(new SpeechCaptureResult(null, null) { RecognizedAsEmpty = true });

        var (owner, turnContext) = CreateCaptureTurn();

        await owner.CaptureAsync(turnContext, InputMode.Voice, CancellationToken.None);

        VerifyNoSpeechEventAbsent();
        _telemetry.VerifyFieldRecognitionWarning(turnContext, FormVoiceCommandFieldErrorCodes.RecognizedAsEmpty);
        _speechService.VerifyAll();
    }

    [Fact]
    public async Task CaptureAsync_WhenNothingWasSpokenAtAll_IsStillRecordedAsNoInput()
    {
        // Ohne RecognizedAsEmpty wird eine leere Antwort weiterhin als NoInput erfasst.
        CaptureTurnFixture.SetupVoiceCapture(_speechService)
            .ReturnsAsync(new SpeechCaptureResult(null, null));

        var (owner, turnContext) = CreateCaptureTurn();

        await owner.CaptureAsync(turnContext, InputMode.Voice, CancellationToken.None);

        _telemetry.VerifyFieldRecognitionWarning(turnContext, FormVoiceCommandFieldErrorCodes.NoInput);
    }

    [Fact]
    public async Task CaptureAsync_WhenCaptureWasInterrupted_DoesNotCountItAsAParticipantWhoSaidNothing()
    {
        // Eine unterbrochene Aufnahme erhält ihren eigenen Fehlercode und darf keinen zusätzlichen Eintrag für ausbleibende Sprache auslösen.
        CaptureTurnFixture.SetupVoiceCapture(_speechService)
            .ReturnsAsync(new SpeechCaptureResult(
                null,
                null,
                SpeechCaptureFailureCodes.CaptureInterrupted,
                true));

        var (owner, turnContext) = CreateCaptureTurn();

        await owner.CaptureAsync(turnContext, InputMode.Voice, CancellationToken.None);

        VerifyNoSpeechEventAbsent();
        _telemetry.VerifyFieldRecognitionWarning(turnContext, FormVoiceCommandFieldErrorCodes.CaptureInterrupted);
        _speechService.VerifyAll();
    }

    [Fact]
    public async Task CaptureAsync_WhenSilencePersistsAcrossManyTurns_AlwaysStaysFieldLocalNeverAborts()
    {
        // Sieben aufeinanderfolgende NoSpeechDetectedException-Ergebnisse dürfen hier weder absenden noch den Dialog beenden.
        _speechService.ForwardConfirmationCaptureToValueCapture();
        CaptureTurnFixture.SetupVoiceCapture(_speechService)
            .ThrowsAsync(new NoSpeechDetectedException());

        var (owner, turnContext) = CreateCaptureTurn();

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
        CaptureTurnFixture.SetupVoiceCapture(_speechService)
            .ReturnsAsync(new SpeechCaptureResult("max mustermann", 90));

        var (owner, turnContext) = CreateCaptureTurn();

        var result = await owner.CaptureAsync(turnContext, InputMode.Voice, CancellationToken.None);

        Assert.False(result.HasFinalResult);
        Assert.Equal("max mustermann", result.Transcript);
        VerifyNoSpeechEventAbsent();
        _speechService.VerifyAll();
    }

    private (FormVoiceCommandFieldTranscriptCapture Capture, FormVoiceCommandFieldTurnContext Context) CreateCaptureTurn()
    {
        var owner = new FormVoiceCommandFieldTranscriptCapture(
            _speechService.Object,
            new FormVoiceCommandFieldErrorHandlingService(
                _telemetry.Object, _speechService.Object, new FormVoiceCommandSpokenOutputReplayBuffer(), new CaptureReplayPolicy()));
        var turn = FormVoiceCommandFieldTranscriptBranchTestTurn.CreateAtFieldPrompt(_telemetry.Object);
        return (owner, turn);
    }

    private void VerifyNoSpeechEventAbsent()
        => _telemetry.Verify(
            t => t.TrackNoSpeechDetected(It.IsAny<EvaluationSession>(), It.IsAny<string>()),
            Times.Never);
}
