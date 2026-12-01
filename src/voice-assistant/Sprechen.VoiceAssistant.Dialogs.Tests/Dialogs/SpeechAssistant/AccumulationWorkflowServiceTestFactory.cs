using Microsoft.Extensions.Logging.Abstractions;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class AccumulationWorkflowServiceTestFactory
{
    public static FormVoiceCommandDigitsWorkflowService CreateDigits(
        IEvaluationFormTelemetry telemetry,
        IFormVoiceCommandSpeechService speechService,
        IFormTranscriptParser parser,
        CharacterAccumulationAnchoredCommandFlow? anchoredCommandFlow = null)
        => new(
            new CharacterAccumulationWorkflowDriver(NullLogger<CharacterAccumulationWorkflowDriver>.Instance),
            anchoredCommandFlow ?? AnchoredCommandFlowTestFactory.Create(),
            new DigitsAccumulationStrategyFactory(
                parser,
                new DigitsWorkflowCommandResolver(
                    new DigitsWorkflowLocalCommandMapper(),
                    new DigitsWorkflowGlobalCommandMapper()),
                new DigitsWorkflowCommandActionFlow(
                    telemetry,
                    speechService,
                    new DigitsWorkflowNoValuePrompt(speechService)),
                new DigitsWorkflowInputRejectionFlow(new WorkflowUnrecognizedInputAnnouncer(telemetry, speechService)),
                new DigitsWorkflowTranscriptCapture(speechService)));

    public static FormVoiceCommandSetWorkflowService CreateSet(
        IEvaluationFormTelemetry telemetry,
        IFormVoiceCommandSpeechService speechService,
        IFormTranscriptParser parser,
        CharacterAccumulationAnchoredCommandFlow? anchoredCommandFlow = null)
        => new(
            new CharacterAccumulationWorkflowDriver(NullLogger<CharacterAccumulationWorkflowDriver>.Instance),
            anchoredCommandFlow ?? AnchoredCommandFlowTestFactory.Create(),
            new SetAccumulationStrategyFactory(
                new SetWorkflowCommandResolver(new SetWorkflowGlobalCommandMapper()),
                new SetWorkflowCommandActionFlow(telemetry),
                new SetWorkflowInputRejectionFlow(new WorkflowUnrecognizedInputAnnouncer(telemetry, speechService)),
                parser,
                speechService));
}
