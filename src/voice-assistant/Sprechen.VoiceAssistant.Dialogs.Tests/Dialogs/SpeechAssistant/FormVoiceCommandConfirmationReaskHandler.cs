using Moq;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class FormVoiceCommandConfirmationReaskHandler
{
    internal static FormVoiceCommandConfirmationHandler Create(
        IEvaluationTelemetry telemetry,
        IFormVoiceCommandGlobalCommandRouter router,
        IFormVoiceCommandSpeechService speech)
    {
        var executionService = new FormVoiceCommandGlobalCommandExecutionService(telemetry, router);
        var presenter = FormVoiceCommandConfirmationValuePresenterFixture.CreatePresenter(speech);
        var decisionService = FormVoiceCommandFieldInteractionApplyFactory.CreateConfirmationDecisionService(
            speech,
            new FormTranscriptParser(new YesNoTranscriptClassifier(), new ModeledNegationParticleResolver()));
        return new FormVoiceCommandConfirmationHandler(
            presenter,
            decisionService,
            new FormVoiceCommandConfirmationRepairActionFlow(telemetry, speech, executionService),
            new FormVoiceCommandConfirmedFieldCompletionFlow(
                speech,
                Mock.Of<IEarconPlayer>(),
                new FormClosingReviewTurnFlow(speech, executionService)),
            new FormVoiceCommandFieldErrorHandlingService(telemetry, speech, new FormVoiceCommandSpokenOutputReplayBuffer(), new CaptureReplayPolicy()));
    }
}
