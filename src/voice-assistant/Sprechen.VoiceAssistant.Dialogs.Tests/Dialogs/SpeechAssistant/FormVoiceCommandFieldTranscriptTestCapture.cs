using Moq;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class FormVoiceCommandFieldTranscriptTestCapture
{
    internal static Mock<IFormVoiceCommandSpeechService> CreateSpeechServiceWithFieldTranscript(string transcript)
    {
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
            .Returns<string, string, FormVoiceCommandCaptureSettings, Action, SpeechCaptureTelemetryContext?, RecognitionProfile, SpeechKeyterms?, CancellationToken>((_, _, _, onStartListening, _, _, _, _) =>
            {
                onStartListening();
                return Task.FromResult(new SpeechCaptureResult(transcript, null));
            });
        return speechService;
    }

    internal static Task<FormVoiceCommandFieldOrchestrationResult> RunFieldTurnAsync(
        FormVoiceCommandFieldTranscriptOrchestrator orchestrator,
        FormVoiceCommandFieldTurnContext turn,
        InputMode inputMode)
    {
        turn.StateTracker.BeginFieldPrompt(turn.Field.FieldGroupId);
        return orchestrator.OrchestrateAsync(
            turn,
            inputMode,
            announceReadOnlyFieldGroupContent: false,
            CancellationToken.None);
    }
}
