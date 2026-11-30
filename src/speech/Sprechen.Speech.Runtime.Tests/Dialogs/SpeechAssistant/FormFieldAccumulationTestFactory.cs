using Microsoft.Extensions.Logging.Abstractions;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class FormFieldAccumulationTestFactory
{
    public static FormVoiceCommandSpellingWorkflowService CreateSpellingWorkflow(
        IFormVoiceCommandSpeechService speechService,
        IEvaluationFormTelemetry formTelemetry,
        IFormTranscriptParser parser,
        IPhoneticSpellOutRenderer renderer,
        FormVoiceCommandGlobalCommandExecutionService? commandExecutionService = null)
        => new(
            CreateDriver(),
            AnchoredCommandFlowTestFactory.Create(commandExecutionService),
            new SpellingAccumulationStrategyFactory(
                new SpellingWorkflowCommandResolver(
                    new SpellingWorkflowLocalCommandMapper(),
                    new SpellingWorkflowGlobalCommandMapper()),
                parser,
                speechService,
                new SpellingWorkflowCommandActionFlow(
                    formTelemetry,
                    speechService,
                    new SpellingWorkflowNoValuePrompt(speechService)),
                new SpellingWorkflowInputRejectionFlow(
                    new WorkflowUnrecognizedInputAnnouncer(formTelemetry, speechService)),
                renderer));

    public static PhoneticSpellOutRenderer CreateRenderer()
        => new(EmbeddedFormTranscriptLexiconProvider.Instance);

    public static FormTranscriptParser CreateParser()
        => new(new YesNoTranscriptClassifier(), new ModeledNegationParticleResolver());

    public static FormVoiceCommandDigitsTranscriptBranch CreateDigitsBranch(
        IEvaluationFormTelemetry telemetry,
        IFormVoiceCommandSpeechService speechService,
        IFormTranscriptParser parser,
        FormVoiceCommandGlobalCommandExecutionService? commandExecutionService = null)
        => new(CreateDigitsWorkflow(telemetry, speechService, parser, commandExecutionService));

    public static FormVoiceCommandDigitsWorkflowService CreateDigitsWorkflow(
        IEvaluationFormTelemetry telemetry,
        IFormVoiceCommandSpeechService speechService,
        IFormTranscriptParser parser,
        FormVoiceCommandGlobalCommandExecutionService? commandExecutionService = null)
        => new(
            CreateDriver(),
            AnchoredCommandFlowTestFactory.Create(commandExecutionService),
            new DigitsAccumulationStrategyFactory(
                parser,
                new DigitsWorkflowCommandResolver(
                    new DigitsWorkflowLocalCommandMapper(),
                    new DigitsWorkflowGlobalCommandMapper()),
                new DigitsWorkflowCommandActionFlow(
                    telemetry,
                    speechService,
                    new DigitsWorkflowNoValuePrompt(speechService)),
                new DigitsWorkflowInputRejectionFlow(
                    new WorkflowUnrecognizedInputAnnouncer(telemetry, speechService)),
                new DigitsWorkflowTranscriptCapture(speechService)));

    public static FormVoiceCommandSetTranscriptBranch CreateSetBranch(
        IEvaluationFormTelemetry telemetry,
        IFormVoiceCommandSpeechService speechService,
        IFormTranscriptParser parser,
        FormVoiceCommandGlobalCommandExecutionService commandExecutionService)
        => new(
            new FormVoiceCommandSetWorkflowService(
                CreateDriver(),
                AnchoredCommandFlowTestFactory.Create(commandExecutionService),
                new SetAccumulationStrategyFactory(
                    new SetWorkflowCommandResolver(new SetWorkflowGlobalCommandMapper()),
                    new SetWorkflowCommandActionFlow(telemetry),
                    new SetWorkflowInputRejectionFlow(
                        new WorkflowUnrecognizedInputAnnouncer(telemetry, speechService)),
                    parser,
                    speechService)));

    private static CharacterAccumulationWorkflowDriver CreateDriver()
        => new(NullLogger<CharacterAccumulationWorkflowDriver>.Instance);
}
