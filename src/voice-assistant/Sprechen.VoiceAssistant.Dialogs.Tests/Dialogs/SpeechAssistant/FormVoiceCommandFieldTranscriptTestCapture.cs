using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldInteractionSpeechFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class FormVoiceCommandFieldTranscriptTestCapture
{
    internal static Mock<IFormVoiceCommandSpeechService> CreateSpeechServiceWithFieldTranscript(string transcript)
    {
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        SetupValueCapture(speechService, transcript);
        return speechService;
    }

    internal static void SetupSpellingCaptureWithoutSpeech(
        Mock<IFormVoiceCommandSpeechService> speechService,
        SpeechInputAcceptanceFeedback feedback)
        => speechService
            .Setup(s => s.CaptureTranscriptAsync(
                It.Is<FormValueCaptureRequest>(request =>
                    request.IsoCode == "de"
                    && request.CaptureSettings.InputAcceptanceFeedback == feedback
                    && request.RecognitionProfile == RecognitionProfile.Spelling),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new NoSpeechDetectedException());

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
