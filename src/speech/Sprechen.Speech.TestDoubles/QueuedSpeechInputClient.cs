using System.Collections.Concurrent;
using AppRecognitionProfile = Sprechen.Speech.App.Contracts.Services.RecognitionProfile;
using AppSpeechTranscript = Sprechen.Speech.App.Contracts.Services.SpeechTranscript;

namespace Sprechen.Speech.TestDoubles;

/// <summary>
/// Liefert vorbereitete Aufnahmen und Transkripte für Dialogtests.
/// <c>RecordCallCount</c> zählt erst erfolgreich ausgelesene Aufnahmen.
/// Eine angegebene Anfangsstillefrist begrenzt das Warten auf die Warteschlange;
/// eine konfigurierte Aufnahmeverzögerung liegt davor.
/// </summary>
public sealed class QueuedSpeechInputClient : ISpeechInputClient, IModeAwareSpeechCaptureClient
{
    private readonly object _gate = new();
    private readonly QueuedSpeechCapture _capture;
    private readonly Queue<Func<AppSpeechTranscript>> _transcripts = new();
    private readonly ConcurrentQueue<(string? LanguageCode, string Text)> _speechToTextCalls = new();
    private readonly List<SpeechKeyterms?> _observedKeyterms = [];
    private int _speechToTextCallCount;

    /// <summary>
    /// Die übergebenen Schlüsselbegriffe in der Reihenfolge der Aufzeichnung.
    /// Ein null-Eintrag bedeutet, dass dieser Aufruf keine Schlüsselbegriffe übergeben hat.
    /// </summary>
    public IReadOnlyList<SpeechKeyterms?> ObservedKeyterms
    {
        get { lock (_gate) { return _observedKeyterms.ToArray(); } }
    }

    public QueuedSpeechInputClient()
        : this(TimeSpan.Zero)
    {
    }

    public QueuedSpeechInputClient(TimeSpan recordDelay)
    {
        _capture = new QueuedSpeechCapture(_gate, recordDelay);
    }

    public IReadOnlyCollection<(string? LanguageCode, string Text)> SpeechToTextCalls => _speechToTextCalls.ToArray();

    public int RecordCallCount => _capture.RecordCallCount;

    public int SpeechToTextCallCount => Volatile.Read(ref _speechToTextCallCount);

    public IReadOnlyList<SpeechCaptureMode> RecordModes => _capture.RecordModes;

    /// <summary>
    /// Die angegebenen Anfangsstillefristen. Bei null setzt dieses Testdouble
    /// keine eigene Frist für das Warten auf die nächste Aufnahme.
    /// </summary>
    public IReadOnlyList<TimeSpan?> AnswerWindows => _capture.AnswerWindows;

    public Task RequestMicrophoneAccessAsync(CancellationToken cancellationToken)
        => Task.CompletedTask;

    public Task EnsureCaptureSessionReadyAsync(CancellationToken cancellationToken)
        => Task.CompletedTask;

    public Task StopAsync(CancellationToken cancellationToken)
        => Task.CompletedTask;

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

    public Task<CapturedSpeechAudio> RecordAsync(CancellationToken cancellationToken)
        => _capture.RecordAsync(SpeechCaptureMode.Listening, initialSilenceTimeout: null, cancellationToken);

    public Task<CapturedSpeechAudio> RecordAsync(SpeechCaptureMode captureMode, CancellationToken cancellationToken)
        => _capture.RecordAsync(captureMode, initialSilenceTimeout: null, cancellationToken);

    public Task<CapturedSpeechAudio> RecordAsync(
        SpeechCaptureMode captureMode,
        TimeSpan initialSilenceTimeout,
        CancellationToken cancellationToken)
        => _capture.RecordAsync(captureMode, initialSilenceTimeout, cancellationToken);

    /// <summary>
    /// Liefert keinen Cursor, weil dieses Testdouble keinen Aufnahmering besitzt.
    /// </summary>
    public SampleCursor? SnapshotLiveCaptureCursor() => null;

    /// <summary>
    /// Liest die nächste vorbereitete Aufnahme und ignoriert den Startcursor,
    /// weil dieses Testdouble keinen Aufnahmering besitzt.
    /// </summary>
    public Task<CapturedSpeechAudio> RecordAsync(
        SpeechCaptureMode captureMode,
        TimeSpan initialSilenceTimeout,
        SampleCursor startCursor,
        CancellationToken cancellationToken)
        => _capture.RecordAsync(captureMode, initialSilenceTimeout, cancellationToken);

    public Task<AppSpeechTranscript> SpeechToTextAsync(CapturedSpeechAudio utterance, string? languageCode, AppRecognitionProfile recognitionProfile, CancellationToken cancellationToken, SpeechKeyterms? keyterms = null)
    {
        ArgumentNullException.ThrowIfNull(utterance);

        Interlocked.Increment(ref _speechToTextCallCount);
        lock (_gate)
        {
            _observedKeyterms.Add(keyterms);

            if (_transcripts.Count == 0)
            {
                throw new InvalidOperationException("No transcript is queued.");
            }

            var transcript = _transcripts.Dequeue().Invoke();
            _speechToTextCalls.Enqueue((languageCode, transcript.Text));
            return Task.FromResult(transcript);
        }
    }

    public Task WaitForRecordCallCountAsync(int expectedCount, TimeSpan timeout)
        => _capture.WaitForRecordCallCountAsync(expectedCount, timeout);
}
