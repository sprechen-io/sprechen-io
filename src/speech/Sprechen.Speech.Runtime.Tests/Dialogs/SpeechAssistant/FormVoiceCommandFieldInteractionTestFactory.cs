namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class FormVoiceCommandFieldInteractionTestFactory
{
    internal static FormVoiceCommandFieldInteractionHandler CreateForDialog(
        IEvaluationTelemetry telemetry,
        IFormVoiceCommandSpeechService speechService,
        IFormVoiceCommandGlobalCommandRouter commandRouter)
        => Create(telemetry, speechService, commandRouter, routeAccumulationCommands: false);

    // Die Feldkomponenten verwenden protokollierende Ausgabedoubles. Der echte
    // PhoneticSpellOutRenderer macht zugelassene Wertausgabe bei Buchstabierung
    // und Bestätigung in den aufgezeichneten Anforderungen sichtbar.
    internal static FormVoiceCommandFieldInteractionHandler CreateForSpelling(
        IEvaluationTelemetry telemetry,
        IFormVoiceCommandSpeechService speechService,
        IFormVoiceCommandGlobalCommandRouter commandRouter,
        IEarconPlayer earconPlayer)
        => Create(
            telemetry,
            speechService,
            commandRouter,
            routeAccumulationCommands: true,
            earconPlayer,
            FormFieldAccumulationTestFactory.CreateRenderer());

    private static FormVoiceCommandFieldInteractionHandler Create(
        IEvaluationTelemetry telemetry,
        IFormVoiceCommandSpeechService speechService,
        IFormVoiceCommandGlobalCommandRouter commandRouter,
        bool routeAccumulationCommands,
        IEarconPlayer? earconPlayer = null,
        IPhoneticSpellOutRenderer? renderer = null)
    {
        var commandExecutionService = new FormVoiceCommandGlobalCommandExecutionService(telemetry, commandRouter);
        var replayBuffer = new FormVoiceCommandSpokenOutputReplayBuffer();
        var errorHandlingService = new FormVoiceCommandFieldErrorHandlingService(
            telemetry,
            speechService,
            replayBuffer,
            new CaptureReplayPolicy());
        var parser = FormFieldAccumulationTestFactory.CreateParser();
        var ambiguityTelemetry = new FormVoiceCommandInputVsCommandTelemetry(telemetry, new InputVsCommandResolutionStrategyMapper());

        var accumulationCommands = routeAccumulationCommands ? commandExecutionService : null;
        var digitsBranch = FormFieldAccumulationTestFactory.CreateDigitsBranch(
            telemetry, speechService, parser, accumulationCommands);
        var spellingWorkflowService = FormFieldAccumulationTestFactory.CreateSpellingWorkflow(
            speechService,
            telemetry,
            parser,
            renderer ?? FormFieldAccumulationTestFactory.CreateRenderer(),
            accumulationCommands);

        var transcriptOrchestrator = new FormVoiceCommandFieldTranscriptOrchestrator(
            new FormVoiceCommandFieldTranscriptCapture(speechService, errorHandlingService),
            new FormVoiceCommandTranscriptInterpretationService(),
            new ParsedCommandBranch(
                commandExecutionService,
                errorHandlingService,
                ambiguityTelemetry,
                FormVoiceCommandFieldConfirmationTestFactory.CreateDecisionService(speechService, parser),
                telemetry),
            new FormVoiceCommandFieldEntryDependencies(
                new FormVoiceCommandInputAvailabilityGuard(errorHandlingService),
                new FormVoiceCommandConfirmationTranscriptCapture(speechService),
                new FormVoiceCommandReadOnlyFieldSpeaker(speechService.SpeakSafeAsync, replayBuffer)),
            new FormVoiceCommandFieldValueTranscriptRouter(
                new FormVoiceCommandDateComponentTranscriptBranch(
                    new DateComponentEntryWorkflowDriver(speechService, parser, parser)),
                digitsBranch,
                new FormVoiceCommandSpellingTranscriptBranch(spellingWorkflowService),
                FormFieldAccumulationTestFactory.CreateSetBranch(telemetry, speechService, parser, commandExecutionService),
                new FormVoiceCommandAmbiguityTranscriptBranch(
                    new FormVoiceCommandAmbiguityResolver(),
                    errorHandlingService,
                    ambiguityTelemetry)));

        var fieldApplyService = FormVoiceCommandFieldConfirmationTestFactory.CreateApplyService(
            telemetry,
            speechService,
            earconPlayer,
            renderer ?? FormFieldAccumulationTestFactory.CreateRenderer(),
            parser,
            commandExecutionService,
            errorHandlingService);

        return new FormVoiceCommandFieldInteractionHandler(
            telemetry,
            speechService,
            transcriptOrchestrator,
            fieldApplyService,
            replayBuffer);
    }
}
