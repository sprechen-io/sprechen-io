using Moq;
using System.Collections.Immutable;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldTranscriptOrchestratorTestFactory;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldTranscriptTestField;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldTranscriptTestCapture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandFieldTranscriptOrchestratorCaptureTests))]
public sealed class FormVoiceCommandFieldTranscriptOrchestratorLiteralModeTests
{
    // Im wörtlichen Modus wird „weiter“ zur Verarbeitung als Feldwert zurückgegeben, bevor der Befehlszweig aufgerufen wird.
    [Fact]
    public async Task OrchestrateAsync_WhenLiteralModeAndParsedNonOffCommand_ReturnsTranscriptForApplyWithoutExecuting()
    {
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Loose);
        var speechService = CreateSpeechServiceWithFieldTranscript("weiter");

        var router = new Mock<IFormVoiceCommandGlobalCommandRouter>(MockBehavior.Strict);
        var orchestrator = CreateOrchestrator(telemetry.Object, speechService.Object, router.Object);

        var turn = await CreateMinimalFieldTurnAsync(telemetry.Object, "session-literal-capture");

        var result = await RunFieldTurnAsync(orchestrator, turn, InputMode.Literal);

        Assert.False(result.HasFinalResult);
        Assert.Equal("weiter", result.RequiredTranscriptForApply);
        Assert.Null(result.AmbiguityTelemetry);

        router.VerifyNoOtherCalls();
        telemetry.Verify(t => t.TrackGlobalCommand(It.IsAny<EvaluationSession>(), It.IsAny<string>()), Times.Never);
    }

    // Im wörtlichen Modus bleibt auch „hilfe“ ein Feldwert; der Befehlsrouter wird nicht aufgerufen.
    [Fact]
    public async Task OrchestrateAsync_WhenLiteralModeAndHelpUtterance_CapturesAsValueWithoutSpeakingHelp()
    {
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Loose);
        var speechService = CreateSpeechServiceWithFieldTranscript("hilfe");

        var router = new Mock<IFormVoiceCommandGlobalCommandRouter>(MockBehavior.Strict);
        var orchestrator = CreateOrchestrator(telemetry.Object, speechService.Object, router.Object);

        var turn = await CreateMinimalFieldTurnAsync(telemetry.Object, "session-literal-help");

        var result = await RunFieldTurnAsync(orchestrator, turn, InputMode.Literal);

        Assert.False(result.HasFinalResult);
        Assert.Equal("hilfe", result.RequiredTranscriptForApply);
        Assert.Null(result.AmbiguityTelemetry);
        router.VerifyNoOtherCalls();
        telemetry.Verify(t => t.TrackGlobalCommand(It.IsAny<EvaluationSession>(), It.IsAny<string>()), Times.Never);
    }

    // Die drei Formen zum Beenden des wörtlichen Modus werden als InputModeLiteralOff an den Router weitergegeben.
    [Theory]
    [InlineData("wörtlich aus")]
    [InlineData("literal aus")]
    [InlineData("befehl wörtlich aus")]
    public async Task OrchestrateAsync_WhenLiteralModeAndLiteralOffCommand_ExecutesModeSwitch(
        string literalOffUtterance)
    {
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Loose);
        var speechService = CreateSpeechServiceWithFieldTranscript(literalOffUtterance);

        var expectedDialogResult = VoiceCommandDialogResult.BackToFormSelection(
            "app",
            "current",
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase));
        var router = new Mock<IFormVoiceCommandGlobalCommandRouter>(MockBehavior.Strict);
        router
            .Setup(r => r.TryHandleAsync(
                CommandId.From(GlobalCommandIds.InputModeLiteralOff),
                It.IsAny<FormVoiceCommandGlobalCommandContext>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedDialogResult);

        var orchestrator = CreateOrchestrator(telemetry.Object, speechService.Object, router.Object);

        var turn = await CreateMinimalFieldTurnAsync(telemetry.Object, "session-literal-off");

        var result = await RunFieldTurnAsync(orchestrator, turn, InputMode.Literal);

        Assert.True(result.HasFinalResult);
        Assert.Same(expectedDialogResult, result.FinalResult!.DialogResult);
        router.VerifyAll();
    }
}
