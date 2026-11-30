namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class SpellingFieldInteractionTestFactory
{
    // Die Feldkomponenten verwenden protokollierende Ausgabedoubles. Der echte
    // PhoneticSpellOutRenderer macht zugelassene Wertausgabe bei Buchstabierung
    // und Bestätigung in den aufgezeichneten Anforderungen sichtbar.
    public static FormVoiceCommandFieldInteractionHandler Create(
        IEvaluationTelemetry telemetry,
        IFormVoiceCommandSpeechService speechService,
        IFormVoiceCommandGlobalCommandRouter commandRouter,
        IEarconPlayer earconPlayer)
    {
        var renderer = FormFieldAccumulationTestFactory.CreateRenderer();
        var commandExecutionService = new FormVoiceCommandGlobalCommandExecutionService(telemetry, commandRouter);
        var replayBuffer = new FormVoiceCommandSpokenOutputReplayBuffer();
        var errorHandlingService = new FormVoiceCommandFieldErrorHandlingService(
            telemetry,
            speechService,
            replayBuffer,
            new CaptureReplayPolicy());
        var parser = FormFieldAccumulationTestFactory.CreateParser();
        var ambiguityTelemetry = new FormVoiceCommandInputVsCommandTelemetry(telemetry, new InputVsCommandResolutionStrategyMapper());

        var spellingWorkflowService = FormFieldAccumulationTestFactory.CreateSpellingWorkflow(
            speechService, telemetry, parser, renderer, commandExecutionService);

        var transcriptOrchestrator = new FormVoiceCommandFieldTranscriptOrchestrator(
            new FormVoiceCommandFieldTranscriptCapture(speechService, errorHandlingService),
            new FormVoiceCommandTranscriptInterpretationService(),
            new ParsedCommandBranch(
                commandExecutionService,
                errorHandlingService,
                ambiguityTelemetry,
                SpellingFieldConfirmationTestFactory.CreateDecisionService(speechService, parser),
                telemetry),
            new FormVoiceCommandFieldEntryDependencies(
                new FormVoiceCommandInputAvailabilityGuard(errorHandlingService),
                new FormVoiceCommandConfirmationTranscriptCapture(speechService),
                new FormVoiceCommandReadOnlyFieldSpeaker(speechService, replayBuffer)),
            new FormVoiceCommandFieldValueTranscriptRouter(
                new FormVoiceCommandDateComponentTranscriptBranch(
                    new DateComponentEntryWorkflowDriver(speechService, parser, parser)),
                FormFieldAccumulationTestFactory.CreateDigitsBranch(telemetry, speechService, parser, commandExecutionService),
                new FormVoiceCommandSpellingTranscriptBranch(spellingWorkflowService),
                FormFieldAccumulationTestFactory.CreateSetBranch(telemetry, speechService, parser, commandExecutionService),
                new FormVoiceCommandAmbiguityTranscriptBranch(
                    new FormVoiceCommandAmbiguityResolver(),
                    errorHandlingService,
                    ambiguityTelemetry)));

        var fieldApplyService = SpellingFieldConfirmationTestFactory.CreateApplyService(
            telemetry, speechService, earconPlayer, renderer, parser, commandExecutionService, errorHandlingService);

        return new FormVoiceCommandFieldInteractionHandler(
            telemetry,
            speechService,
            transcriptOrchestrator,
            fieldApplyService,
            replayBuffer);
    }
}
