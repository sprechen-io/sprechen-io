using Microsoft.Extensions.Logging.Abstractions;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class SpellingWorkflowServiceTestFactory
{
    public static FormVoiceCommandSpellingWorkflowService Create(
        IEvaluationFormTelemetry telemetry,
        IFormVoiceCommandSpeechService speechService,
        IFormTranscriptParser parser,
        IPhoneticSpellOutRenderer renderer,
        CharacterAccumulationAnchoredCommandFlow? anchoredCommandFlow = null,
        IDialogDecisionSink? decisionSink = null)
        => new(
            new CharacterAccumulationWorkflowDriver(NullLogger<CharacterAccumulationWorkflowDriver>.Instance),
            anchoredCommandFlow ?? AnchoredCommandFlowTestFactory.Create(),
            new SpellingAccumulationStrategyFactory(
                new SpellingWorkflowCommandResolver(
                    new SpellingWorkflowLocalCommandMapper(),
                    new SpellingWorkflowGlobalCommandMapper()),
                parser,
                speechService,
                new SpellingWorkflowCommandActionFlow(
                    telemetry,
                    speechService,
                    new SpellingWorkflowNoValuePrompt(speechService)),
                new SpellingWorkflowInputRejectionFlow(
                    new WorkflowUnrecognizedInputAnnouncer(telemetry, speechService)),
                renderer),
            decisionSink);
}
