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
