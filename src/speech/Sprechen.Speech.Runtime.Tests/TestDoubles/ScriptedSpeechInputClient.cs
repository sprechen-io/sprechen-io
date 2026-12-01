namespace Sprechen.Speech.Runtime.Tests.TestDoubles;

internal sealed class ScriptedSpeechInputClient : ISpeechInputClient, IModeAwareSpeechCaptureClient
{
    private readonly object _gate = new();
    private readonly ScriptedSpeechCapture _capture;
    private readonly Queue<Func<SpeechTranscript>> _transcripts = new();
    private readonly Queue<(string? LanguageCode, RecognitionProfile Profile, SpeechKeyterms? Keyterms)> _speechToTextCalls = new();
    private int _speechToTextCallCount;

    public ScriptedSpeechInputClient()
    {
        _capture = new ScriptedSpeechCapture(_gate);
        Script = new SpeechInputScript(_gate, _capture, _transcripts);
    }

    public SpeechInputScript Script { get; }

    public int RecordCallCount => _capture.RecordCallCount;

    public int SpeechToTextCallCount => Volatile.Read(ref _speechToTextCallCount);

    /// <summary>
    /// Zeichnet Sprache, Erkennungsprofil und Schlüsselbegriffe für die Prüfung
    /// auf; sie verändern die vorbereiteten Transkripte nicht.
    /// </summary>
    public IReadOnlyCollection<(string? LanguageCode, RecognitionProfile Profile, SpeechKeyterms? Keyterms)> SpeechToTextCalls
    {
        get
        {
            lock (_gate)
            {
                return _speechToTextCalls.ToArray();
            }
        }
    }

    public IReadOnlyList<SpeechCaptureMode> RecordModes => _capture.RecordModes;

    public IReadOnlyList<TimeSpan?> InitialSilenceTimeouts => _capture.InitialSilenceTimeouts;

    public IReadOnlyList<SampleCursor?> StartCursors => _capture.StartCursors;

    public SampleCursor? SnapshotLiveCaptureCursor() => _capture.LiveCaptureCursor;

    public Task RequestMicrophoneAccessAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task EnsureCaptureSessionReadyAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task<CapturedSpeechAudio> RecordAsync(CancellationToken cancellationToken)
        => RecordAsync(SpeechCaptureMode.Listening, cancellationToken);

    public async Task<CapturedSpeechAudio> RecordAsync(SpeechCaptureMode captureMode, CancellationToken cancellationToken)
        => await _capture.RecordAsync(captureMode, initialSilenceTimeout: null, cancellationToken).ConfigureAwait(false);

    public async Task<CapturedSpeechAudio> RecordAsync(
        SpeechCaptureMode captureMode,
        TimeSpan initialSilenceTimeout,
        CancellationToken cancellationToken)
        => await _capture.RecordAsync(captureMode, initialSilenceTimeout, cancellationToken).ConfigureAwait(false);

    public async Task<CapturedSpeechAudio> RecordAsync(
        SpeechCaptureMode captureMode,
        TimeSpan initialSilenceTimeout,
        SampleCursor startCursor,
        CancellationToken cancellationToken)
        => await _capture.RecordFromCursorAsync(captureMode, initialSilenceTimeout, startCursor, cancellationToken).ConfigureAwait(false);

    public async Task<SpeechTranscript> SpeechToTextAsync(CapturedSpeechAudio utterance, string? languageCode, RecognitionProfile recognitionProfile, CancellationToken cancellationToken, SpeechKeyterms? keyterms = null)
    {
        ArgumentNullException.ThrowIfNull(utterance);

        // Auch vorbereitete Ergebnisse sollen erst nach einer asynchronen Fortsetzung zurückkommen.
        await Task.Yield();

        // Der Test kann die Fortsetzung gezielt freigeben, statt sich auf Thread-Pool-Timing zu verlassen.
        var hold = Script.RecognitionHold;
        if (hold is not null)
        {
            await hold.ConfigureAwait(false);
        }

        Interlocked.Increment(ref _speechToTextCallCount);
        lock (_gate)
        {
            _speechToTextCalls.Enqueue((languageCode, recognitionProfile, keyterms));
            if (_transcripts.Count == 0)
            {
                throw new InvalidOperationException("No transcript is queued.");
            }

            return _transcripts.Dequeue().Invoke();
        }
    }
}
