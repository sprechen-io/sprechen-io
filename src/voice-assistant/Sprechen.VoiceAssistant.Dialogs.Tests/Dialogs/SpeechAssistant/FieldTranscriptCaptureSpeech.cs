using Moq;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class FieldTranscriptCaptureSpeech
{
    internal static void RespondWith(
        Mock<IFormVoiceCommandSpeechService> speechService,
        string transcript,
        int? confidence,
        Action<FormVoiceCommandCaptureSettings, SpeechKeyterms?> observeCapture)
    {
        speechService
            .Setup(s => s.CaptureTranscriptAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<FormVoiceCommandCaptureSettings>(),
                It.IsAny<Action>(),
                It.IsAny<SpeechCaptureTelemetryContext?>(),
                It.IsAny<RecognitionProfile>(),
                It.IsAny<SpeechKeyterms?>(),
                It.IsAny<CancellationToken>()))
            .Returns<string, string, FormVoiceCommandCaptureSettings, Action, SpeechCaptureTelemetryContext?, RecognitionProfile, SpeechKeyterms?, CancellationToken>(
                (_, _, captureSettings, onStartListening, _, _, keyterms, _) =>
                {
                    observeCapture(captureSettings, keyterms);
                    onStartListening();
                    return Task.FromResult(new SpeechCaptureResult(transcript, confidence));
                });
    }
}
