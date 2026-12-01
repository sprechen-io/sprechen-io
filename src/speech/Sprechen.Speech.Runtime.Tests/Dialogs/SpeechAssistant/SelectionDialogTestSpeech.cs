using Microsoft.Extensions.Logging.Abstractions;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class SelectionDialogTestSpeech
{
    internal static async Task EnqueueUtterancesAsync(
        QueuedSpeechInputClient speechClient,
        params (string Text, int? ConfidencePercent)[] utterances)
    {
        if (utterances.Length > 0)
        {
            await speechClient.Queue.EnqueuePcmUtterancesAsync(utterances.Length, [1], utterances);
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
