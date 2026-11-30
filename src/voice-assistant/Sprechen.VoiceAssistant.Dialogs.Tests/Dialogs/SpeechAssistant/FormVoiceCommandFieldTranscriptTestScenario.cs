using Moq;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldTranscriptOrchestratorTestFactory;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldTranscriptTestCapture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldTranscriptTestField;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal sealed class FormVoiceCommandFieldTranscriptTestScenario(IFormVoiceCommandSpeechService speechService)
{
    internal Mock<IEvaluationTelemetry> Telemetry { get; } = new(MockBehavior.Loose);
    internal Mock<IFormVoiceCommandGlobalCommandRouter> Router { get; } = new(MockBehavior.Strict);

    internal async Task<FormVoiceCommandFieldOrchestrationResult> RunAsync(
        string sessionId,
        InputMode inputMode,
        FormContract? contract = null)
    {
        var orchestrator = CreateOrchestrator(Telemetry.Object, speechService, Router.Object);
        var turn = await CreateMinimalFieldTurnAsync(Telemetry.Object, sessionId, contract);
        return await RunFieldTurnAsync(orchestrator, turn, inputMode);
    }
}
