using Moq;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class FormVoiceCommandFieldConfirmationTestFactory
{
    public static FormVoiceCommandFieldApplyService CreateApplyService(
        IEvaluationTelemetry telemetry,
        IFormVoiceCommandSpeechService speechService,
        IEarconPlayer? earconPlayer,
        IPhoneticSpellOutRenderer renderer,
        IFormTranscriptParser parser,
        FormVoiceCommandGlobalCommandExecutionService commandExecutionService,
        FormVoiceCommandFieldErrorHandlingService errorHandlingService)
    {
        var presenter = new FormVoiceCommandConfirmationValuePresenter(speechService, renderer);
        var decisionService = CreateDecisionService(speechService, parser);
        var repairActionFlow = new FormVoiceCommandConfirmationRepairActionFlow(telemetry, speechService, commandExecutionService);
        var spellingEscalation = new FormVoiceCommandSpellingEscalationFlow(
            new SpellingConfidenceEscalationPolicy(),
            presenter,
            decisionService,
            repairActionFlow,
            earconPlayer ?? Mock.Of<IEarconPlayer>());

        return new FormVoiceCommandFieldApplyService(
            telemetry,
            telemetry,
            new FormVoiceCommandConfirmationHandler(
                presenter,
                decisionService,
                repairActionFlow,
                new FormVoiceCommandConfirmedFieldCompletionFlow(
                    speechService,
                    earconPlayer ?? Mock.Of<IEarconPlayer>(),
                    new FormClosingReviewTurnFlow(speechService, commandExecutionService)),
                errorHandlingService),
            new FormVoiceCommandAdditionalFieldProposalHandler(
                telemetry,
                new FormVoiceCommandConfirmationTranscriptCapture(speechService),
                FormFieldAccumulationTestFactory.CreateParser(),
                speechService),
            failureFlow: new(telemetry, errorHandlingService, presenter, spellingEscalation, new FormRepairReasonResolver()));
    }

    public static FormVoiceCommandConfirmationDecisionService CreateDecisionService(
        IFormVoiceCommandSpeechService speechService,
        IFormTranscriptParser parser)
        => new(
            new FormVoiceCommandConfirmationTranscriptCapture(speechService),
            new FormVoiceCommandConfirmationTranscriptInterpreter(
                new FormVoiceCommandConfirmationCommandDecisionMapper(),
                parser),
            new FormVoiceCommandConfirmationMissingDecisionPolicy());
}
