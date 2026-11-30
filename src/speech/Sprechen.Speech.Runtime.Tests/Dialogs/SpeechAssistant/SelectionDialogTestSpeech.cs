using Microsoft.Extensions.Logging.Abstractions;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class SelectionDialogTestSpeech
{
    internal static async Task EnqueueUtterancesAsync(
        QueuedSpeechInputClient speechClient,
        params (string Text, int? ConfidencePercent)[] utterances)
    {
        foreach (var _ in utterances)
        {
            await speechClient.Queue.EnqueueRecordingAsync(new CapturedSpeechAudio(SpeechAudioMimeType.Pcm, new[] { new byte[] { 1 } }));
        }

        foreach (var (text, confidencePercent) in utterances)
        {
            speechClient.Queue.EnqueueTranscript(text, confidencePercent);
        }
    }

    internal static SelectionDialogSpeechTurnRunner CreateTurnRunner(
        ISpeechCaptureClient captureClient,
        IModeAwareSpeechCaptureClient modeAwareCaptureClient,
        ISpeechRecognitionClient recognitionClient,
        RecordingTextToSpeechPlayer tts)
        => new(
            new NoOpClientMessageBus().Signals,
            captureClient,
            modeAwareCaptureClient,
            new SpeechRecognitionWorker(recognitionClient),
            tts,
            NullLogger<SelectionDialogSpeechTurnRunner>.Instance);
}
