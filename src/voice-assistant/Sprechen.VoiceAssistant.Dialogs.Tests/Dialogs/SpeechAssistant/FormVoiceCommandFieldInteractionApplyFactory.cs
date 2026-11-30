using Moq;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class FormVoiceCommandFieldInteractionApplyFactory
{
    internal static FormVoiceCommandFieldApplyService CreateFieldApplyService(
        IEvaluationTelemetry telemetry,
        IFormVoiceCommandSpeechService speechService,
        FormVoiceCommandGlobalCommandExecutionService commandExecutionService,
        FormVoiceCommandFieldErrorHandlingService errorHandlingService,
        IFormTranscriptParser parser)
    {
        var presenter = new FormVoiceCommandConfirmationValuePresenter(
            speechService,
            new PhoneticSpellOutRenderer(EmbeddedFormTranscriptLexiconProvider.Instance));
        var confirmationDecisionService = CreateConfirmationDecisionService(speechService, parser);
        var repairActionFlow = new FormVoiceCommandConfirmationRepairActionFlow(telemetry, speechService, commandExecutionService);
        var spellingEscalationFlow = new FormVoiceCommandSpellingEscalationFlow(
            new SpellingConfidenceEscalationPolicy(),
            presenter,
            confirmationDecisionService,
            repairActionFlow,
            Mock.Of<IEarconPlayer>());

        return new FormVoiceCommandFieldApplyService(
            telemetry,
            telemetry,
            new FormVoiceCommandConfirmationHandler(
                presenter,
                confirmationDecisionService,
                repairActionFlow,
                new FormVoiceCommandConfirmedFieldCompletionFlow(
                    speechService,
                    Mock.Of<IEarconPlayer>(),
                    new FormClosingReviewTurnFlow(speechService, commandExecutionService)),
                errorHandlingService),
            new FormVoiceCommandAdditionalFieldProposalHandler(
                telemetry,
                new FormVoiceCommandConfirmationTranscriptCapture(speechService),
                new FormTranscriptParser(new YesNoTranscriptClassifier(), new ModeledNegationParticleResolver()),
                speechService),
            failureFlow: new(telemetry, errorHandlingService, presenter, spellingEscalationFlow, new FormRepairReasonResolver()));
    }

    internal static FormVoiceCommandConfirmationDecisionService CreateConfirmationDecisionService(
        IFormVoiceCommandSpeechService speechService,
        IFormTranscriptParser parser)
        => new(
            new FormVoiceCommandConfirmationTranscriptCapture(speechService),
            new FormVoiceCommandConfirmationTranscriptInterpreter(
                new FormVoiceCommandConfirmationCommandDecisionMapper(),
                parser),
            new FormVoiceCommandConfirmationMissingDecisionPolicy());
}
