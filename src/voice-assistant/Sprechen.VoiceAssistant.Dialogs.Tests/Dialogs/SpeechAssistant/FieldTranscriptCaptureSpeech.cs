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
        speechService.SetupValueCapture()
            .ReturnsCapture(
                (_, _, captureSettings, onStartListening, _, _, keyterms, _) =>
                {
                    observeCapture(captureSettings, keyterms);
                    onStartListening();
                    return Task.FromResult(new SpeechCaptureResult(transcript, confidence));
                });
    }
}
