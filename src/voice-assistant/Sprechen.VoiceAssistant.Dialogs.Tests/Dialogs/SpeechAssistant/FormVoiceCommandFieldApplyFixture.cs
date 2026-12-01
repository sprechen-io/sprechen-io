using Moq;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class FormVoiceCommandFieldApplyFixture
{
    internal static FormVoiceCommandFieldApplyService CreateService(
        IEvaluationTelemetry telemetry,
        IFormVoiceCommandSpeechService speechService,
        IFormVoiceCommandGlobalCommandRouter commandRouter,
        IFormVoiceCommandSubmissionService submissionService,
        IEarconPlayer? earconPlayer = null,
        IEarconPlayer? spellingEarconPlayer = null)
    {
        var commandExecutionService = new FormVoiceCommandGlobalCommandExecutionService(telemetry, commandRouter);
        var confirmationDecisionService = CreateConfirmationDecisionService(speechService, new FormTranscriptParser(new YesNoTranscriptClassifier(), new ModeledNegationParticleResolver()));
        var earcon = earconPlayer ?? Mock.Of<IEarconPlayer>();
        var presenter = new FormVoiceCommandConfirmationValuePresenter(
            speechService,
            new PhoneticSpellOutRenderer(EmbeddedFormTranscriptLexiconProvider.Instance));
        var errorHandlingService = new FormVoiceCommandFieldErrorHandlingService(telemetry, speechService, new FormVoiceCommandSpokenOutputReplayBuffer(), new CaptureReplayPolicy());
        var confirmationHandler = new FormVoiceCommandConfirmationHandler(
            presenter,
            confirmationDecisionService,
            new FormVoiceCommandConfirmationRepairActionFlow(telemetry, speechService, commandExecutionService),
            new FormVoiceCommandConfirmedFieldCompletionFlow(
                speechService,
                earcon,
                new FormClosingReviewTurnFlow(speechService, commandExecutionService)),
            errorHandlingService);
        var spellingEscalationFlow = new FormVoiceCommandSpellingEscalationFlow(
            new SpellingConfidenceEscalationPolicy(),
            presenter,
            confirmationDecisionService,
            new FormVoiceCommandConfirmationRepairActionFlow(telemetry, speechService, commandExecutionService),
            spellingEarconPlayer ?? earcon);

        return new FormVoiceCommandFieldApplyService(
            telemetry,
            telemetry,
            confirmationHandler,
            new FormVoiceCommandAdditionalFieldProposalHandler(
                telemetry,
                new FormVoiceCommandConfirmationTranscriptCapture(speechService),
                new FormTranscriptParser(new YesNoTranscriptClassifier(), new ModeledNegationParticleResolver()),
                speechService),
            failureFlow: new(telemetry, errorHandlingService, presenter, spellingEscalationFlow, new FormRepairReasonResolver()));
    }

    private static FormVoiceCommandConfirmationDecisionService CreateConfirmationDecisionService(
        IFormVoiceCommandSpeechService speechService,
        IFormTranscriptParser transcriptParser)
        => new(
            new FormVoiceCommandConfirmationTranscriptCapture(speechService),
            new FormVoiceCommandConfirmationTranscriptInterpreter(
                new FormVoiceCommandConfirmationCommandDecisionMapper(),
                transcriptParser),
            new FormVoiceCommandConfirmationMissingDecisionPolicy());

    internal static FormVoiceCommandAutoHelpTracker CreateAutoHelpTracker(
        IFormDialogRuntime interpreter,
        IFormVoiceCommandPromptService? promptService = null)
        => new(
            new VoiceDialogSettings { MaxRetries = 0 },
            promptService ?? new Mock<IFormVoiceCommandPromptService>(MockBehavior.Strict).Object,
            new Mock<IFormVoiceCommandDialogStateTracker>(MockBehavior.Loose).Object,
            interpreter,
            isoCode: "de");

    internal static void PrepareTrackerForApply(FormVoiceCommandStateTracker stateTracker, string fieldGroupId)
    {
        stateTracker.BeginFieldPrompt(fieldGroupId);
        stateTracker.BeginListening();
        stateTracker.BeginInterpretation();
    }
}
