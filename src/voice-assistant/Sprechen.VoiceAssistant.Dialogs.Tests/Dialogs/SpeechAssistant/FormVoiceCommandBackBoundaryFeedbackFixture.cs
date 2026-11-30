using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal sealed record FormVoiceCommandBackBoundaryFeedbackFixture(
    FormVoiceCommandNavigationHandler Handler,
    Mock<IFormDialogRuntime> Interpreter,
    Mock<IFormVoiceCommandSpeechService> SpeechService,
    Mock<IEvaluationFormTelemetry> Telemetry)
{
    internal static FormVoiceCommandBackBoundaryFeedbackFixture Create(bool canMoveBack)
    {
        var telemetry = new Mock<IEvaluationFormTelemetry>();
        var speechService = CreateSpeechService();
        var interpreter = CreateInterpreter(canMoveBack);
        var handler = new FormVoiceCommandNavigationHandler(
            telemetry.Object, Mock.Of<IFormVoiceCommandSubmissionService>(), speechService.Object);
        return new(handler, interpreter, speechService, telemetry);
    }

    internal FormVoiceCommandGlobalCommandContext CreateContext(VoiceDialogSettings? voiceSettings = null)
        => FormNavigationNextContext.CreateBack(Interpreter.Object, voiceSettings);

    private static Mock<IFormDialogRuntime> CreateInterpreter(bool canMoveBack)
    {
        var interpreter = new Mock<IFormDialogRuntime>(MockBehavior.Strict);
        interpreter.Setup(i => i.TryMoveFocusBackAsync()).ReturnsAsync(canMoveBack);
        return interpreter;
    }

    private static Mock<IFormVoiceCommandSpeechService> CreateSpeechService()
    {
        var speechService = new Mock<IFormVoiceCommandSpeechService>();
        speechService
            .Setup(s => s.SpeakSafeAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<VoiceDialogSettings>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        return speechService;
    }
}
