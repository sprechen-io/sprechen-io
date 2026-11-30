using Moq;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class DateComponentEntryWorkflowTestFixture
{
    internal static DateComponentEntryWorkflowDriver CreateDriver(
        Func<string, Action, (string? Transcript, int? Confidence)> capture)
    {
        var parser = new FormTranscriptParser(new YesNoTranscriptClassifier(), new ModeledNegationParticleResolver());
        var speech = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Loose);
        speech.SetupValueCapture()
            .ReturnsCapture(
                (prompt, _, _, onStartListening, _, _, _, _) =>
                {
                    var (transcript, confidence) = capture(prompt, onStartListening);
                    return transcript is null
                        ? Task.FromException<SpeechCaptureResult>(new NoSpeechDetectedException())
                        : Task.FromResult(new SpeechCaptureResult(transcript, confidence));
                });

        return new DateComponentEntryWorkflowDriver(speech.Object, parser, parser);
    }
}
