namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class FormVoiceCommandFieldTranscriptOrchestratorTestFactory
{
    private static DateComponentEntryWorkflowDriver CreateDateComponentEntryWorkflowDriver(
        IFormVoiceCommandSpeechService speechService)
    {
        var parser = new FormTranscriptParser(new YesNoTranscriptClassifier(), new ModeledNegationParticleResolver());
        return new DateComponentEntryWorkflowDriver(speechService, parser, parser);
    }

    internal static FormVoiceCommandFieldTranscriptOrchestrator CreateOrchestrator(
        IEvaluationTelemetry telemetry,
        IFormVoiceCommandSpeechService speechService,
        IFormVoiceCommandGlobalCommandRouter router)
    {
        var commandExecutionService = new FormVoiceCommandGlobalCommandExecutionService(telemetry, router);
        var replayBuffer = new FormVoiceCommandSpokenOutputReplayBuffer();
        var errorHandlingService = new FormVoiceCommandFieldErrorHandlingService(telemetry, speechService, replayBuffer, new CaptureReplayPolicy());
        var digitsWorkflowService = AccumulationWorkflowServiceTestFactory.CreateDigits(
            telemetry,
            speechService,
            new FormTranscriptParser(new YesNoTranscriptClassifier(), new ModeledNegationParticleResolver()));
        var ambiguityTelemetry = new FormVoiceCommandInputVsCommandTelemetry(
            telemetry,
            new InputVsCommandResolutionStrategyMapper());
        return new FormVoiceCommandFieldTranscriptOrchestrator(
            new FormVoiceCommandFieldTranscriptCapture(speechService, errorHandlingService),
            new FormVoiceCommandTranscriptInterpretationService(),
            new ParsedCommandBranch(
                commandExecutionService,
                errorHandlingService,
                ambiguityTelemetry,
                new FormVoiceCommandConfirmationDecisionService(
                    new FormVoiceCommandConfirmationTranscriptCapture(speechService),
                    new FormVoiceCommandConfirmationTranscriptInterpreter(
                        new FormVoiceCommandConfirmationCommandDecisionMapper(),
                        new FormTranscriptParser(new YesNoTranscriptClassifier(), new ModeledNegationParticleResolver())),
                    new FormVoiceCommandConfirmationMissingDecisionPolicy()),
                telemetry),
            new FormVoiceCommandFieldEntryDependencies(
                new FormVoiceCommandInputAvailabilityGuard(errorHandlingService),
                new FormVoiceCommandConfirmationTranscriptCapture(speechService),
                new FormVoiceCommandReadOnlyFieldSpeaker(speechService.SpeakSafeAsync, replayBuffer)),
            new FormVoiceCommandFieldValueTranscriptRouter(
                new FormVoiceCommandDateComponentTranscriptBranch(
                    CreateDateComponentEntryWorkflowDriver(speechService)),
                new FormVoiceCommandDigitsTranscriptBranch(digitsWorkflowService),
                new FormVoiceCommandSpellingTranscriptBranch(CreateSpellingWorkflowService(telemetry, speechService)),
                new FormVoiceCommandSetTranscriptBranch(
                    AccumulationWorkflowServiceTestFactory.CreateSet(
                        telemetry,
                        speechService,
                        new FormTranscriptParser(new YesNoTranscriptClassifier(), new ModeledNegationParticleResolver()))),
                new FormVoiceCommandAmbiguityTranscriptBranch(
                    new FormVoiceCommandAmbiguityResolver(),
                    errorHandlingService,
                    ambiguityTelemetry)));
    }

    private static FormVoiceCommandSpellingWorkflowService CreateSpellingWorkflowService(
        IEvaluationTelemetry telemetry,
        IFormVoiceCommandSpeechService speechService)
        => SpellingWorkflowServiceTestFactory.Create(
            telemetry,
            speechService,
            new FormTranscriptParser(new YesNoTranscriptClassifier(), new ModeledNegationParticleResolver()),
            new PhoneticSpellOutRenderer(EmbeddedFormTranscriptLexiconProvider.Instance));
}
