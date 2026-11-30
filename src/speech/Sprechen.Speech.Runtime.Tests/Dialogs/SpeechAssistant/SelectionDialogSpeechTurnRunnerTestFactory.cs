using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Sprechen.Speech.App.Contracts.Services;
using Sprechen.Speech.Runtime.Tests.TestDoubles;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.SelectionDialogRuntimeTestDefinition;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class SelectionDialogSpeechTurnRunnerTestFactory
{
    internal static SelectionDialogListeningTurn CreateListeningTurn(
        ISpeechCaptureRecordingIndicator indicator,
        ScriptedSpeechInputClient speechClient,
        ILogger? logger = null)
    {
        var transcriber = new SelectionDialogSpeechTranscriber(new SpeechRecognitionWorker(speechClient));
        var failureMapper = new SelectionDialogRecoverableSpeechFailureMapper(NullLogger.Instance);
        return new SelectionDialogListeningTurn(
            indicator,
            speechClient,
            transcriber,
            failureMapper,
            logger ?? NullLogger.Instance);
    }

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

    internal static ValueTask EnqueueEmptyPcmRecordingAsync(SpeechInputScript script)
        => script.EnqueueRecordStepAsync(_ => Task.FromResult(EmptyAudio()));

    internal static ValueTask EnqueueNoSpeechRecordingAsync(SpeechInputScript script)
        => script.EnqueueRecordStepAsync(_ => throw new NoSpeechDetectedException());

    internal static async Task EnqueueRecordedTranscriptAsync(SpeechInputScript script, string transcript)
    {
        await EnqueueEmptyPcmRecordingAsync(script);
        script.EnqueueTranscript(transcript);
    }

    internal static async Task EnqueueThreeEmptySpeechAttemptsAsync(SpeechInputScript script)
    {
        for (var i = 0; i < 3; i++)
        {
            await EnqueueRecordedTranscriptAsync(script, string.Empty);
        }
    }

    internal static Task<SpeechCaptureResult> SpeakAndListenWithBargeInAsync(
        SelectionDialogSpeechTurnRunner runner,
        int noInputTimeoutMs,
        CancellationToken cancellationToken)
        => runner.SpeakAndListenAsync(
            SelectionDialogPrompt.FromText("prompt"),
            "de",
            DefaultInteractionSettings with { AllowBargeIn = true },
            noInputTimeoutMs,
            cancellationToken);
}
