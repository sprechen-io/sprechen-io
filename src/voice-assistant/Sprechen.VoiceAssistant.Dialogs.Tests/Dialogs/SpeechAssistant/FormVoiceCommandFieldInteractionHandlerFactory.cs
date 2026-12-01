using Moq;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldInteractionCommandFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class FormVoiceCommandFieldInteractionHandlerFactory
{
    internal static FormVoiceCommandFieldInteractionHandler CreateSubmitFieldInteractionHandler(
        IEvaluationTelemetry telemetry,
        IFormVoiceCommandSpeechService speechService,
        EvaluationSession session)
    {
        var submissionService = CreateBlockedSubmissionService(session);
        var router = CreateSubmitRouter();
        return CreateFieldInteractionHandler(telemetry, speechService, submissionService.Object, router.Object);
    }

    internal static FormVoiceCommandFieldInteractionHandler CreateFieldInteractionHandler(
        IEvaluationTelemetry telemetry,
        IFormVoiceCommandSpeechService speechService,
        IFormVoiceCommandGlobalCommandRouter commandRouter)
        => CreateFieldInteractionHandler(
            telemetry,
            speechService,
            new Mock<IFormVoiceCommandSubmissionService>(MockBehavior.Strict).Object,
            commandRouter);

    internal static FormVoiceCommandFieldInteractionHandler CreateFieldInteractionHandler(
        IEvaluationTelemetry telemetry,
        IFormVoiceCommandSpeechService speechService,
        IFormVoiceCommandSubmissionService submissionService,
        IFormVoiceCommandGlobalCommandRouter commandRouter)
    {
        var commandExecutionService = new FormVoiceCommandGlobalCommandExecutionService(
            telemetry,
            commandRouter);
        var replayBuffer = new FormVoiceCommandSpokenOutputReplayBuffer();
        var errorHandlingService = new FormVoiceCommandFieldErrorHandlingService(
            telemetry,
            speechService,
            replayBuffer,
            new CaptureReplayPolicy());
        var parser = new FormTranscriptParser(new YesNoTranscriptClassifier(), new ModeledNegationParticleResolver());
        var transcriptOrchestrator = FormVoiceCommandFieldInteractionTranscriptFactory.CreateTranscriptOrchestrator(
            telemetry, speechService, commandExecutionService, errorHandlingService, replayBuffer, parser);
        var fieldApplyService = FormVoiceCommandFieldInteractionApplyFactory.CreateFieldApplyService(
            telemetry, speechService, commandExecutionService, errorHandlingService, parser);

        return new FormVoiceCommandFieldInteractionHandler(
            telemetry,
            speechService,
            transcriptOrchestrator,
            fieldApplyService,
            replayBuffer);
    }
}
