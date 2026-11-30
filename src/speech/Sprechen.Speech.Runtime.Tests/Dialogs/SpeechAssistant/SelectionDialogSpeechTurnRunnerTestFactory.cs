using Microsoft.Extensions.Logging.Abstractions;
using Sprechen.Speech.App.Contracts.Services;
using Sprechen.Speech.Runtime.Tests.TestDoubles;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class SelectionDialogSpeechTurnRunnerTestFactory
{
    internal static SelectionDialogSpeechTurnRunner CreateSpeechTurnRunner(
        ScriptedSpeechInputClient speechClient,
        ITextToSpeechPlayer textToSpeechPlayer)
    {
        return CreateSpeechTurnRunner(speechClient, speechClient, speechClient, textToSpeechPlayer);
    }

    internal static SelectionDialogSpeechTurnRunner CreateSpeechTurnRunner(
        ISpeechCaptureClient captureClient,
        ISpeechRecognitionClient recognitionClient,
        ITextToSpeechPlayer textToSpeechPlayer)
    {
        return CreateSpeechTurnRunner(
            captureClient,
            ModeAwareSpeechCapture.Required(captureClient),
            recognitionClient,
            textToSpeechPlayer);
    }

    private static SelectionDialogSpeechTurnRunner CreateSpeechTurnRunner(
        ISpeechCaptureClient captureClient,
        IModeAwareSpeechCaptureClient modeAwareSpeechCaptureClient,
        ISpeechRecognitionClient recognitionClient,
        ITextToSpeechPlayer textToSpeechPlayer)
    {
        return CreateSpeechTurnRunner(
            captureClient,
            modeAwareSpeechCaptureClient,
            new SpeechRecognitionWorker(recognitionClient),
            textToSpeechPlayer);
    }

    internal static SelectionDialogSpeechTurnRunner CreateSpeechTurnRunner(
        ISpeechCaptureClient captureClient,
        IModeAwareSpeechCaptureClient modeAwareSpeechCaptureClient,
        SpeechRecognitionWorker speechRecognitionWorker,
        ITextToSpeechPlayer textToSpeechPlayer)
    {
        return new SelectionDialogSpeechTurnRunner(
            new SynchronousClientMessageBus().Signals,
            captureClient,
            modeAwareSpeechCaptureClient,
            speechRecognitionWorker,
            textToSpeechPlayer,
            NullLogger<SelectionDialogSpeechTurnRunner>.Instance);
    }

    internal static CapturedSpeechAudio EmptyAudio() =>
        new(SpeechAudioMimeType.Pcm, [Array.Empty<byte>()]);
}
