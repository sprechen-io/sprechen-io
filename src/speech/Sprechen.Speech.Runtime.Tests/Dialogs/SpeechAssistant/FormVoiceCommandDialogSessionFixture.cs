namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class FormVoiceCommandDialogSessionFixture
{
    internal static FormVoiceCommandSessionLifecycle CreateLifecycle(
        IEvaluationTelemetry telemetry,
        ISpeechCaptureFeedback speechCaptureFeedback,
        IFormDialogRuntimeFactory runtimeFactory,
        FormVoiceCommandSessionSurfacePublisher surfacePublisher,
        IFormVoiceCommandSpeechService speechService,
        IEarconPlayer earconPlayer)
        => new(
            telemetry,
            telemetry,
            speechCaptureFeedback,
            runtimeFactory,
            surfacePublisher,
            new FormVoiceCommandTerminalFeedbackOwner(
                speechService,
                earconPlayer,
                new FormVoiceCommandTerminalWorkLifetime()));
}
