using Moq;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldInteractionCommandFixture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldTranscriptTestCapture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandFieldTranscriptOrchestratorCaptureTests))]
public sealed class FormVoiceCommandFieldTranscriptOrchestratorLiteralModeTests
{
    // Im wörtlichen Modus wird „weiter“ zur Verarbeitung als Feldwert zurückgegeben, bevor der Befehlszweig aufgerufen wird.
    [Fact]
    public async Task OrchestrateAsync_WhenLiteralModeAndParsedNonOffCommand_ReturnsTranscriptForApplyWithoutExecuting()
    {
        var scenario = CreateScenario("weiter");

        var result = await scenario.RunAsync("session-literal-capture", InputMode.Literal);

        Assert.False(result.HasFinalResult);
        Assert.Equal("weiter", result.RequiredTranscriptForApply);
        Assert.Null(result.AmbiguityTelemetry);

        scenario.Router.VerifyNoOtherCalls();
        scenario.Telemetry.Verify(t => t.TrackGlobalCommand(It.IsAny<EvaluationSession>(), It.IsAny<string>()), Times.Never);
    }

    // Im wörtlichen Modus bleibt auch „hilfe“ ein Feldwert; der Befehlsrouter wird nicht aufgerufen.
    [Fact]
    public async Task OrchestrateAsync_WhenLiteralModeAndHelpUtterance_CapturesAsValueWithoutSpeakingHelp()
    {
        var scenario = CreateScenario("hilfe");

        var result = await scenario.RunAsync("session-literal-help", InputMode.Literal);

        Assert.False(result.HasFinalResult);
        Assert.Equal("hilfe", result.RequiredTranscriptForApply);
        Assert.Null(result.AmbiguityTelemetry);
        scenario.Router.VerifyNoOtherCalls();
        scenario.Telemetry.Verify(t => t.TrackGlobalCommand(It.IsAny<EvaluationSession>(), It.IsAny<string>()), Times.Never);
    }

    // Die drei Formen zum Beenden des wörtlichen Modus werden als InputModeLiteralOff an den Router weitergegeben.
    [Theory]
    [InlineData("wörtlich aus")]
    [InlineData("literal aus")]
    [InlineData("befehl wörtlich aus")]
    public async Task OrchestrateAsync_WhenLiteralModeAndLiteralOffCommand_ExecutesModeSwitch(
        string literalOffUtterance)
    {
        var scenario = CreateScenario(literalOffUtterance);

        var expectedDialogResult = CreateBackToSelectionResult();
        SetupCommand(scenario.Router, GlobalCommandIds.InputModeLiteralOff, expectedDialogResult);

        var result = await scenario.RunAsync("session-literal-off", InputMode.Literal);

        Assert.True(result.HasFinalResult);
        Assert.Same(expectedDialogResult, result.FinalResult!.DialogResult);
        scenario.Router.VerifyAll();
    }

    private static FormVoiceCommandFieldTranscriptTestScenario CreateScenario(string transcript)
        => new(CreateSpeechServiceWithFieldTranscript(transcript).Object);
}
