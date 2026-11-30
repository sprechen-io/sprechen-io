using Moq;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.ParsedCommandBranchTestFixture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldInteractionSpeechFixture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldInteractionCommandFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormVoiceCommandFieldTranscriptBranchTestCollection.Name)]
public sealed class ParsedCommandBranchTests
{
    private readonly Mock<IEvaluationTelemetry> _telemetry = new(MockBehavior.Loose);
    private readonly Mock<IFormVoiceCommandSpeechService> _speechService = CreateStrictSpeechWithConfirmationForwarding();
    private readonly Mock<IFormVoiceCommandGlobalCommandRouter> _router = new(MockBehavior.Strict);

    // Ein als wörtliche Eingabe markierter „weiter“-Befehl bleibt in diesem Zweig unbehandelt.
    // Die Verarbeitung als Feldwert liegt beim aufrufenden Orchestrator.
    [Fact]
    public async Task TryHandleAsync_WhenLiteralModeNonOffCommand_DoesNotHandle()
    {
        var (owner, turnContext) = CreateTurn();

        var result = await owner.TryHandleAsync(
            turnContext,
            CreateNextInterpretation(isLiteralMode: true, shouldExecuteParsedCommand: false),
            sttConfidencePercent: 95,
            CancellationToken.None);

        Assert.Null(result);
        _router.VerifyNoOtherCalls();
        _speechService.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task TryHandleAsync_WhenCommandConfidenceSufficient_ExecutesCommand()
    {
        SetupNextCommand(_router, result: null);
        var (owner, turnContext) = CreateTurn();

        var result = await owner.TryHandleAsync(
            turnContext,
            CreateNextInterpretation(isLiteralMode: false, shouldExecuteParsedCommand: true),
            sttConfidencePercent: 85,
            CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result!.HasFinalResult);
        _router.Verify(RoutedCommand(GlobalCommandIds.Next), Times.Once);
        _telemetry.Verify(
            t => t.TrackCommandRecognitionFailure(
                It.IsAny<EvaluationSession>(),
                It.IsAny<string>(),
                It.IsAny<string?>()),
            Times.Never);
        _speechService.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task TryHandleAsync_WhenCommandConfidenceUncertainAndUserConfirms_ExecutesCommand()
    {
        var yesNoParser = SetupConfirmationAnswer("ja", parsedValue: true);
        SetupNextCommand(_router, result: null);
        var (owner, turnContext) = CreateTurn(yesNoParser);

        var result = await owner.TryHandleAsync(
            turnContext,
            CreateNextInterpretation(isLiteralMode: false, shouldExecuteParsedCommand: true),
            sttConfidencePercent: 70,
            CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result!.HasFinalResult);
        _router.Verify(RoutedCommand(GlobalCommandIds.Next), Times.Once);
    }

    [Fact]
    public async Task TryHandleAsync_WhenCommandConfidenceUncertainAndUserDeclines_RejectsWithReprompt()
    {
        var yesNoParser = SetupConfirmationAnswer("nein", parsedValue: false);
        var (owner, turnContext) = CreateTurn(yesNoParser);

        var result = await owner.TryHandleAsync(
            turnContext,
            CreateNextInterpretation(isLiteralMode: false, shouldExecuteParsedCommand: true),
            sttConfidencePercent: 70,
            CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result!.HasFinalResult);
        _telemetry.VerifyFieldRecognitionWarning(
            turnContext, FormVoiceCommandFieldErrorCodes.LowSttConfidence);
        _router.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task TryHandleAsync_WhenCommandConfidenceInsufficient_RejectsWithoutExecuting()
    {
        AllowGermanFeedback(_speechService);
        var (owner, turnContext) = CreateTurn();

        var result = await owner.TryHandleAsync(
            turnContext,
            CreateNextInterpretation(isLiteralMode: false, shouldExecuteParsedCommand: true),
            sttConfidencePercent: 40,
            CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result!.HasFinalResult);
        _telemetry.VerifyFieldRecognitionWarning(
            turnContext, FormVoiceCommandFieldErrorCodes.LowSttConfidence);
        _telemetry.Verify(
            t => t.TrackCommandRecognitionFailure(
                turnContext.Session,
                FormVoiceCommandFieldErrorCodes.LowSttConfidence,
                null),
            Times.Once);
        _router.VerifyNoOtherCalls();
        _speechService.VerifyValueCapture(Times.Never());
    }

    [Fact]
    public async Task TryHandleAsync_WhenCommandPrefixMatchesNoCommand_EmitsRecognitionFailure()
    {
        AllowGermanFeedback(_speechService);
        var (owner, turnContext) = CreateTurn();

        var result = await owner.TryHandleAsync(
            turnContext,
            CreateNoCommandInterpretation("befehl wolkenkratzer", hasExplicitCommandPrefix: true),
            sttConfidencePercent: 95,
            CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result!.HasFinalResult);
        _telemetry.Verify(
            t => t.TrackCommandRecognitionFailure(
                turnContext.Session,
                FormVoiceCommandFieldErrorCodes.UnknownCommand,
                null),
            Times.Once);
        _router.VerifyNoOtherCalls();
    }

    private (ParsedCommandBranch Branch, FormVoiceCommandFieldTurnContext Context) CreateTurn(
        IFormTranscriptParser? yesNoParser = null)
        => CreateBranchTurn(_telemetry.Object, _speechService.Object, _router.Object, yesNoParser);

    private IFormTranscriptParser SetupConfirmationAnswer(string answer, bool parsedValue)
    {
        AllowGermanFeedback(_speechService);
        CaptureTurnFixture.SetupVoiceCapture(_speechService)
            .ReturnsAsync(new SpeechCaptureResult(answer, 99));
        return CreateYesNoParser(parsedValue);
    }
}
