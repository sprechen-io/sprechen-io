namespace Sprechen.Speech.Runtime.Tests.TestDoubles;

internal sealed class SpeechInputScript
{
    private readonly object _gate;
    private readonly ScriptedSpeechCapture _capture;
    private readonly Queue<Func<SpeechTranscript>> _transcripts;
    private Task? _hold;

    internal SpeechInputScript(object gate, ScriptedSpeechCapture capture, Queue<Func<SpeechTranscript>> transcripts)
    {
        _gate = gate;
        _capture = capture;
        _transcripts = transcripts;
    }

    public SampleCursor? LiveCaptureCursor
    {
        get => _capture.LiveCaptureCursor;
        set => _capture.LiveCaptureCursor = value;
    }

    internal Task? RecognitionHold => Volatile.Read(ref _hold);

    public ValueTask EnqueueRecordStepAsync(Func<CancellationToken, Task<CapturedSpeechAudio>> step)
        => _capture.EnqueueRecordStepAsync(step);

    public void EnqueueTranscript(string text, int? confidencePercent = null)
    {
        EnqueueTranscript(new SpeechTranscript(text, confidencePercent));
    }

    public void EnqueueTranscript(SpeechTranscript transcript)
    {
        ArgumentNullException.ThrowIfNull(transcript);

        lock (_gate)
        {
            _transcripts.Enqueue(() => transcript);
        }
    }

    /// <summary>
    /// Bereitet einen Erkennungsaufruf vor, der mit der angegebenen Ausnahme endet.
    /// </summary>
    public void EnqueueSpeechToTextFault(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);

        lock (_gate)
        {
            _transcripts.Enqueue(() => throw exception);
        }
    }

    /// <summary>
    /// Hält die Transkription an, bis <paramref name="release"/> abgeschlossen ist.
    /// </summary>
    public void HoldCallsUntil(Task release)
    {
        ArgumentNullException.ThrowIfNull(release);
        Volatile.Write(ref _hold, release);
    }
}
