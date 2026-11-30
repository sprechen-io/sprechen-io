using Moq;
using Sprechen.Mda.Contracts.V1.Telemetry;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldTranscriptOrchestratorTestFactory;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldTranscriptTestCapture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldTranscriptTestField;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandFieldTranscriptOrchestratorCaptureTests))]
public sealed class FormVoiceCommandFieldTranscriptOrchestratorCaptureTests
{
    [Fact]
    public async Task OrchestrateAsync_ProtectedSpellingInitialCapture_IsCueFree()
    {
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Loose);
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        speechService
            .Setup(s => s.CaptureTranscriptAsync(
                It.IsAny<string>(),
                "de",
                It.Is<FormVoiceCommandCaptureSettings>(settings =>
                    settings.InputAcceptanceFeedback == SpeechInputAcceptanceFeedback.CueFree),
                It.IsAny<Action>(),
                It.IsAny<SpeechCaptureTelemetryContext?>(),
                RecognitionProfile.Spelling,
                It.IsAny<SpeechKeyterms?>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new NoSpeechDetectedException());

        var router = new Mock<IFormVoiceCommandGlobalCommandRouter>(MockBehavior.Strict);
        var orchestrator = CreateOrchestrator(telemetry.Object, speechService.Object, router.Object);
        var contract = CreateMinimalContract(
            PrivacyClass.Sensitive,
            new SensitiveDataPolicy
            {
                ReadbackPolicy = SensitiveDataPolicyDefaults.ReadbackOptInRequired,
            });
        var turn = await CreateMinimalFieldTurnAsync(telemetry.Object, "protected-spelling", contract);

        var result = await RunFieldTurnAsync(orchestrator, turn, InputMode.Spelling);

        Assert.True(result.HasFinalResult);
        router.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task OrchestrateAsync_PublicSpellingInitialCapture_DefersFeedbackToSemanticReadback()
    {
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Loose);
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        speechService
            .Setup(s => s.CaptureTranscriptAsync(
                It.IsAny<string>(),
                "de",
                It.Is<FormVoiceCommandCaptureSettings>(settings =>
                    settings.InputAcceptanceFeedback == SpeechInputAcceptanceFeedback.PostInterpretation),
                It.IsAny<Action>(),
                It.IsAny<SpeechCaptureTelemetryContext?>(),
                RecognitionProfile.Spelling,
                It.IsAny<SpeechKeyterms?>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new NoSpeechDetectedException());

        var router = new Mock<IFormVoiceCommandGlobalCommandRouter>(MockBehavior.Strict);
        var orchestrator = CreateOrchestrator(telemetry.Object, speechService.Object, router.Object);
        var turn = await CreateMinimalFieldTurnAsync(telemetry.Object, "public-spelling");

        var result = await RunFieldTurnAsync(orchestrator, turn, InputMode.Spelling);

        Assert.True(result.HasFinalResult);
        router.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task OrchestrateAsync_WhenNoSpeechDetected_ReturnsCompletedContinue()
    {
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Loose);
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        speechService
            .Setup(s => s.CaptureTranscriptAsync(
                It.IsAny<string>(),
                "de",
                It.IsAny<FormVoiceCommandCaptureSettings>(),
                It.IsAny<Action>(),
                It.IsAny<SpeechCaptureTelemetryContext?>(),
                It.IsAny<RecognitionProfile>(),
                It.IsAny<SpeechKeyterms?>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new NoSpeechDetectedException());

        var router = new Mock<IFormVoiceCommandGlobalCommandRouter>(MockBehavior.Strict);
        var orchestrator = CreateOrchestrator(telemetry.Object, speechService.Object, router.Object);

        var turn = await CreateMinimalFieldTurnAsync(telemetry.Object, "session-1");
        var session = turn.Session;
        var field = turn.Field;

        var result = await RunFieldTurnAsync(orchestrator, turn, InputMode.Voice);

        Assert.True(result.HasFinalResult);
        Assert.True(result.FinalResult!.ShouldContinue);
        Assert.False(result.FinalResult.WasSubmitted);
        Assert.Null(result.FinalResult.DialogResult);

        telemetry.Verify(t => t.TrackFieldAttempt(session, field.FieldId, InputModes.Voice, false, null), Times.Once);
        telemetry.Verify(t => t.TrackConstraintViolation(
            session,
            field.FieldId,
            FormVoiceCommandFieldErrorCodes.NoSpeechDetected,
            SeverityLevels.Warning,
            TelemetryErrorTriggers.SystemRecognition), Times.Once);
        telemetry.Verify(t => t.TrackRepairAttempt(
            session,
            field.FieldId,
            FormVoiceCommandFieldErrorCodes.NoSpeechDetected), Times.Once);

        router.VerifyNoOtherCalls();
    }
}
