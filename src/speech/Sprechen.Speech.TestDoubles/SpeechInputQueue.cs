using AppSpeechTranscript = Sprechen.Speech.App.Contracts.Services.SpeechTranscript;

namespace Sprechen.Speech.TestDoubles;

/// <summary>
/// Bereitet die Aufnahmen und Erkennungsergebnisse für einen Warteschlangenclient vor.
/// </summary>
public sealed class SpeechInputQueue
{
    private readonly object _gate;
    private readonly QueuedSpeechCapture _capture;
    private readonly Queue<Func<AppSpeechTranscript>> _transcripts;

    internal SpeechInputQueue(object gate, QueuedSpeechCapture capture, Queue<Func<AppSpeechTranscript>> transcripts)
    {
        _gate = gate;
        _capture = capture;
        _transcripts = transcripts;
    }

    public ValueTask EnqueueRecordingAsync(CapturedSpeechAudio utterance)
        => _capture.EnqueueRecordingAsync(utterance);

    internal ValueTask EnqueuePcmRecordingAsync(byte[] pcm)
        => EnqueueRecordingAsync(new CapturedSpeechAudio(SpeechAudioMimeType.Pcm, [pcm.ToArray()]));

    internal async Task EnqueuePcmRecordingsAsync(int count, byte[] pcm)
    {
        for (var index = 0; index < count; index++)
        {
            await EnqueuePcmRecordingAsync(pcm);
        }
    }

    internal async Task EnqueuePcmUtterancesAsync(
        int recordingCount,
        byte[] pcm,
        (string Text, int? ConfidencePercent)[] transcripts)
    {
        await EnqueuePcmRecordingsAsync(recordingCount, pcm);

        foreach (var (text, confidencePercent) in transcripts)
        {
            EnqueueTranscript(text, confidencePercent);
        }
    }

    public void EnqueueTranscript(string text, int? confidencePercent = null)
    {
        lock (_gate)
        {
            _transcripts.Enqueue(() => new AppSpeechTranscript(text, confidencePercent));
        }
    }

    public void EnqueueSpeechToTextException(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);

        lock (_gate)
        {
            _transcripts.Enqueue(() => throw exception);
        }
    }

    public void EnqueueNoSpeechDetected()
        => EnqueueSpeechToTextException(new NoSpeechDetectedException());

    public void ArmVoiceInputPauseOnNextCancellation()
        => _capture.ArmVoiceInputPauseOnNextCancellation();
}
