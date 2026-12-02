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
                (request, _) =>
                {
                    observeCapture(request.CaptureSettings, request.Keyterms);
                    request.OnStartListening();
                    return Task.FromResult(new SpeechCaptureResult(transcript, confidence));
                });
    }
}
