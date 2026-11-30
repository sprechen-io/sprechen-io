using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.Telemetry;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.ParsedCommandBranchTestFixture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldInteractionSpeechFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormVoiceCommandFieldTranscriptBranchTestCollection.Name)]
public sealed class ParsedCommandBranchTests
{
    // Ein als wörtliche Eingabe markierter „weiter“-Befehl bleibt in diesem Zweig unbehandelt.
    // Die Verarbeitung als Feldwert liegt beim aufrufenden Orchestrator.
    [Fact]
    public async Task TryHandleAsync_WhenLiteralModeNonOffCommand_DoesNotHandle()
    {
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Loose);
        var speechService = CreateStrictSpeechWithConfirmationForwarding();
        var router = new Mock<IFormVoiceCommandGlobalCommandRouter>(MockBehavior.Strict);
        var (owner, turnContext) = CreateBranchTurn(telemetry.Object, speechService.Object, router.Object);

        var result = await owner.TryHandleAsync(
            turnContext,
            CreateNextInterpretation(isLiteralMode: true, shouldExecuteParsedCommand: false),
            sttConfidencePercent: 95,
            CancellationToken.None);

        Assert.Null(result);
        router.VerifyNoOtherCalls();
        speechService.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task TryHandleAsync_WhenCommandConfidenceSufficient_ExecutesCommand()
    {
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Loose);
        var speechService = CreateStrictSpeechWithConfirmationForwarding();
        var router = new Mock<IFormVoiceCommandGlobalCommandRouter>(MockBehavior.Strict);
        SetupNextCommand(router, result: null);
        var (owner, turnContext) = CreateBranchTurn(telemetry.Object, speechService.Object, router.Object);

        var result = await owner.TryHandleAsync(
            turnContext,
            CreateNextInterpretation(isLiteralMode: false, shouldExecuteParsedCommand: true),
            sttConfidencePercent: 85,
            CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result!.HasFinalResult);
        router.Verify(
            r => r.TryHandleAsync(
                CommandId.From(GlobalCommandIds.Next), It.IsAny<FormVoiceCommandGlobalCommandContext>(), It.IsAny<CancellationToken>()),
            Times.Once);
        telemetry.Verify(
            t => t.TrackCommandRecognitionFailure(
                It.IsAny<EvaluationSession>(),
                It.IsAny<string>(),
                It.IsAny<string?>()),
            Times.Never);
        speechService.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task TryHandleAsync_WhenCommandConfidenceUncertainAndUserConfirms_ExecutesCommand()
    {
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Loose);
        var speechService = CreateStrictSpeechWithConfirmationForwarding();
        AllowGermanFeedback(speechService);
        CaptureTurnFixture.SetupVoiceCapture(speechService)
            .ReturnsAsync(new SpeechCaptureResult("ja", 99));
        var router = new Mock<IFormVoiceCommandGlobalCommandRouter>(MockBehavior.Strict);
        SetupNextCommand(router, result: null);
        var yesNoParser = CreateYesNoParser(parsedValue: true);
        var (owner, turnContext) = CreateBranchTurn(telemetry.Object, speechService.Object, router.Object, yesNoParser);

        var result = await owner.TryHandleAsync(
            turnContext,
            CreateNextInterpretation(isLiteralMode: false, shouldExecuteParsedCommand: true),
            sttConfidencePercent: 70,
            CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result!.HasFinalResult);
        router.Verify(
            r => r.TryHandleAsync(
                CommandId.From(GlobalCommandIds.Next), It.IsAny<FormVoiceCommandGlobalCommandContext>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task TryHandleAsync_WhenCommandConfidenceUncertainAndUserDeclines_RejectsWithReprompt()
    {
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Loose);
        var speechService = CreateStrictSpeechWithConfirmationForwarding();
        AllowGermanFeedback(speechService);
        CaptureTurnFixture.SetupVoiceCapture(speechService)
            .ReturnsAsync(new SpeechCaptureResult("nein", 99));
        var router = new Mock<IFormVoiceCommandGlobalCommandRouter>(MockBehavior.Strict);
        var yesNoParser = CreateYesNoParser(parsedValue: false);
        var (owner, turnContext) = CreateBranchTurn(telemetry.Object, speechService.Object, router.Object, yesNoParser);

        var result = await owner.TryHandleAsync(
            turnContext,
            CreateNextInterpretation(isLiteralMode: false, shouldExecuteParsedCommand: true),
            sttConfidencePercent: 70,
            CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result!.HasFinalResult);
        telemetry.Verify(
            t => t.TrackConstraintViolation(
                turnContext.Session,
                turnContext.Field.FieldId,
                FormVoiceCommandFieldErrorCodes.LowSttConfidence,
                SeverityLevels.Warning,
                TelemetryErrorTriggers.SystemRecognition),
            Times.Once);
        router.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task TryHandleAsync_WhenCommandConfidenceInsufficient_RejectsWithoutExecuting()
    {
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Loose);
        var speechService = CreateStrictSpeechWithConfirmationForwarding();
        AllowGermanFeedback(speechService);
        var router = new Mock<IFormVoiceCommandGlobalCommandRouter>(MockBehavior.Strict);
        var (owner, turnContext) = CreateBranchTurn(telemetry.Object, speechService.Object, router.Object);

        var result = await owner.TryHandleAsync(
            turnContext,
            CreateNextInterpretation(isLiteralMode: false, shouldExecuteParsedCommand: true),
            sttConfidencePercent: 40,
            CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result!.HasFinalResult);
        telemetry.Verify(
            t => t.TrackConstraintViolation(
                turnContext.Session,
                turnContext.Field.FieldId,
                FormVoiceCommandFieldErrorCodes.LowSttConfidence,
                SeverityLevels.Warning,
                TelemetryErrorTriggers.SystemRecognition),
            Times.Once);
        telemetry.Verify(
            t => t.TrackCommandRecognitionFailure(
                turnContext.Session,
                FormVoiceCommandFieldErrorCodes.LowSttConfidence,
                null),
            Times.Once);
        router.VerifyNoOtherCalls();
        speechService.VerifyValueCapture(Times.Never());
    }

    [Fact]
    public async Task TryHandleAsync_WhenCommandPrefixMatchesNoCommand_EmitsRecognitionFailure()
    {
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Loose);
        var speechService = CreateStrictSpeechWithConfirmationForwarding();
        AllowGermanFeedback(speechService);
        var router = new Mock<IFormVoiceCommandGlobalCommandRouter>(MockBehavior.Strict);
        var (owner, turnContext) = CreateBranchTurn(telemetry.Object, speechService.Object, router.Object);

        var result = await owner.TryHandleAsync(
            turnContext,
            CreateNoCommandInterpretation("befehl wolkenkratzer", hasExplicitCommandPrefix: true),
            sttConfidencePercent: 95,
            CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result!.HasFinalResult);
        telemetry.Verify(
            t => t.TrackCommandRecognitionFailure(
                turnContext.Session,
                FormVoiceCommandFieldErrorCodes.UnknownCommand,
                null),
            Times.Once);
        router.VerifyNoOtherCalls();
    }
}
