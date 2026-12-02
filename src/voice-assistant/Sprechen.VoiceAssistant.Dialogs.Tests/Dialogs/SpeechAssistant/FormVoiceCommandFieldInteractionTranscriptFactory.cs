namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class FormVoiceCommandFieldInteractionTranscriptFactory
{
    internal static FormVoiceCommandFieldTranscriptOrchestrator CreateTranscriptOrchestrator(
        IEvaluationTelemetry telemetry,
        IFormVoiceCommandSpeechService speechService,
        FormVoiceCommandGlobalCommandExecutionService commandExecutionService,
        FormVoiceCommandFieldErrorHandlingService errorHandlingService,
        FormVoiceCommandSpokenOutputReplayBuffer replayBuffer,
        FormTranscriptParser parser)
    {
        var digitsWorkflowService = AccumulationWorkflowServiceTestFactory.CreateDigits(telemetry, speechService, parser);
        var ambiguityTelemetry = CreateInputVsCommandTelemetry(telemetry);
        return new FormVoiceCommandFieldTranscriptOrchestrator(
            new FormVoiceCommandFieldTranscriptCapture(speechService, errorHandlingService),
            new FormVoiceCommandTranscriptInterpretationService(),
            new ParsedCommandBranch(
                commandExecutionService,
                errorHandlingService,
                ambiguityTelemetry,
                FormVoiceCommandFieldInteractionApplyFactory.CreateConfirmationDecisionService(speechService, parser),
                telemetry),
            new FormVoiceCommandFieldEntryDependencies(
                new FormVoiceCommandInputAvailabilityGuard(errorHandlingService),
                new FormVoiceCommandConfirmationTranscriptCapture(speechService),
                new FormVoiceCommandReadOnlyFieldSpeaker(speechService.SpeakSafeAsync, replayBuffer)),
            new FormVoiceCommandFieldValueTranscriptRouter(
                new FormVoiceCommandDateComponentTranscriptBranch(
                    new DateComponentEntryWorkflowDriver(speechService, parser, parser)),
                new FormVoiceCommandDigitsTranscriptBranch(digitsWorkflowService),
                new FormVoiceCommandSpellingTranscriptBranch(CreateSpellingWorkflowService(telemetry, speechService, parser)),
                new FormVoiceCommandSetTranscriptBranch(
                    AccumulationWorkflowServiceTestFactory.CreateSet(telemetry, speechService, parser)),
                new FormVoiceCommandAmbiguityTranscriptBranch(
                    new FormVoiceCommandAmbiguityResolver(),
                    errorHandlingService,
                    ambiguityTelemetry)));
    }

    private static FormVoiceCommandInputVsCommandTelemetry CreateInputVsCommandTelemetry(
        IEvaluationTelemetry telemetry)
        => new(telemetry, new InputVsCommandResolutionStrategyMapper());

    private static FormVoiceCommandSpellingWorkflowService CreateSpellingWorkflowService(
        IEvaluationTelemetry telemetry,
        IFormVoiceCommandSpeechService speechService,
        FormTranscriptParser parser)
        => SpellingWorkflowServiceTestFactory.Create(
            telemetry,
            speechService,
            parser,
            new PhoneticSpellOutRenderer(EmbeddedFormTranscriptLexiconProvider.Instance));
}
