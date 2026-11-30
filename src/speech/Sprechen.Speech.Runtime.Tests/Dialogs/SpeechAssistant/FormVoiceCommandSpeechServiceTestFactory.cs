using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class FormVoiceCommandSpeechServiceTestFactory
{
    public static IFormVoiceCommandSpeechService Create(
        IEvaluationSessionTelemetry telemetry,
        ISpeechInteractionSignals signals,
        SpeechRecognitionWorker recognitionWorker,
        ITextToSpeechPlayer textToSpeechPlayer,
        IFormVoiceCommandRecordingService recordingService,
        FormVoiceCommandNoInputFeedbackObserver? noInputFeedback = null,
        IFormVoiceCommandSpokenOutputReplayBuffer? replayBuffer = null)
        => Create(
            telemetry,
            (signals, signals),
            recognitionWorker,
            textToSpeechPlayer,
            recordingService,
            noInputFeedback,
            replayBuffer);

    public static IFormVoiceCommandSpeechService CreateWithScriptedInput(
        ScriptedSpeechInputClient speechClient,
        SpeechRecognitionWorker recognitionWorker,
        ITextToSpeechPlayer textToSpeechPlayer,
        ISpeechCaptureRecordingIndicator? recordingIndicator = null)
        => Create(
            Mock.Of<IEvaluationSessionTelemetry>(),
            (recordingIndicator ?? Mock.Of<ISpeechCaptureRecordingIndicator>(), Mock.Of<ISpeechBargeInSignals>()),
            recognitionWorker,
            textToSpeechPlayer,
            new FormVoiceCommandRecordingService(speechClient, speechClient));

    private static IFormVoiceCommandSpeechService Create(
        IEvaluationSessionTelemetry telemetry,
        (ISpeechCaptureRecordingIndicator RecordingIndicator, ISpeechBargeInSignals BargeInSignals) signals,
        SpeechRecognitionWorker recognitionWorker,
        ITextToSpeechPlayer textToSpeechPlayer,
        IFormVoiceCommandRecordingService recordingService,
        FormVoiceCommandNoInputFeedbackObserver? noInputFeedback = null,
        IFormVoiceCommandSpokenOutputReplayBuffer? replayBuffer = null)
    {
        var promptPlayback = new FormVoiceCommandPromptPlayback(textToSpeechPlayer, NullLogger.Instance);
        var captureRunner = new FormVoiceCommandPromptCaptureRunner(
            telemetry,
            signals.RecordingIndicator,
            signals.BargeInSignals,
            recordingService,
            promptPlayback);
        var recognitionRunner = new FormVoiceCommandSpeechRecognitionRunner(recognitionWorker, NullLogger.Instance);
        return new FormVoiceCommandSpeechService(
            recognitionRunner, promptPlayback, captureRunner, noInputFeedback, replayBuffer);
    }
}
