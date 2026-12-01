using System.Linq.Expressions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Moq.Language;
using Moq.Language.Flow;
using Sprechen.Speech.Runtime.Tests.Services;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal sealed class SelectionDialogRuntimeTestCapture
{
    private readonly Mock<ISpeechCaptureClient> _capture = new(MockBehavior.Strict);

    internal Mock<ISpeechRecognitionClient> Recognition { get; } = new(MockBehavior.Strict);

    internal CapturedSpeechAudio Utterance { get; } = new(SpeechAudioMimeType.Pcm, [Array.Empty<byte>()]);

    internal void SetupRecording()
        => _capture.Setup(client => client.RecordAsync(It.IsAny<CancellationToken>())).ReturnsAsync(Utterance);

    internal ISetupSequentialResult<Task<CapturedSpeechAudio>> SetupRecordingSequence()
        => _capture.SetupSequence(client => client.RecordAsync(It.IsAny<CancellationToken>()));

    internal ISetup<ISpeechRecognitionClient, Task<SpeechTranscript>> SetupRecognition()
        => Recognition.Setup(RecognizeUtterance);

    internal ISetupSequentialResult<Task<SpeechTranscript>> SetupRecognitionSequence()
        => Recognition.SetupSequence(RecognizeUtterance);

    internal void SetupRecordedTranscripts(params SpeechTranscript[] transcripts)
    {
        SetupRecording();
        SetupTranscripts(transcripts);
    }

    internal void SetupRecordedEinsConfirmation(params SpeechTranscript[] confirmationTranscripts)
    {
        SetupRecording();
        SetupEinsConfirmationTranscripts(confirmationTranscripts);
    }

    internal void SetupEinsConfirmationTranscripts(params SpeechTranscript[] confirmationTranscripts)
        => SetupTranscripts([new SpeechTranscript("eins", 98), .. confirmationTranscripts]);

    internal void SetupTranscripts(params SpeechTranscript[] transcripts)
    {
        var sequence = SetupRecognitionSequence();
        foreach (var transcript in transcripts)
        {
            sequence.ReturnsAsync(transcript);
        }
    }

    private Expression<Func<ISpeechRecognitionClient, Task<SpeechTranscript>>> RecognizeUtterance
        => client => client.SpeechToTextAsync(
            Utterance,
            "de",
            It.IsAny<RecognitionProfile>(),
            It.IsAny<CancellationToken>(),
            It.IsAny<SpeechKeyterms?>());

    internal SpeechRecognitionWorker CreateWorker()
        => new(Recognition.Object, backoff: new RecordingBackoffPolicy(maxRetries: 1), maxQueueDepth: 1);

    internal SelectionDialogSpeechTurnRunner CreateTurnRunner(ITextToSpeechPlayer player)
        => CreateSpeechTurnRunner(_capture.Object, Recognition.Object, player);

    internal SelectionDialogSpeechTurnRunner CreateTurnRunner(SpeechRecognitionWorker worker, ITextToSpeechPlayer player)
        => CreateSpeechTurnRunner(_capture.Object, worker, player);

    internal static SelectionDialogSpeechTurnRunner CreateSpeechTurnRunner(
        ISpeechCaptureClient captureClient,
        ISpeechRecognitionClient recognitionClient,
        ITextToSpeechPlayer textToSpeechPlayer)
        => CreateSpeechTurnRunner(captureClient, new SpeechRecognitionWorker(recognitionClient), textToSpeechPlayer);

    private static SelectionDialogSpeechTurnRunner CreateSpeechTurnRunner(
        ISpeechCaptureClient captureClient,
        SpeechRecognitionWorker speechRecognitionWorker,
        ITextToSpeechPlayer textToSpeechPlayer)
        => new(
            new SynchronousClientMessageBus().Signals,
            captureClient,
            ModeAwareSpeechCapture.Required(captureClient),
            speechRecognitionWorker,
            textToSpeechPlayer,
            NullLogger<SelectionDialogSpeechTurnRunner>.Instance);
}
