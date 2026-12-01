using System.Threading.Channels;

namespace Sprechen.Speech.TestDoubles;

internal sealed class QueuedSpeechCapture
{
    private readonly object _gate;
    private readonly TimeSpan _recordDelay;
    private readonly Channel<CapturedSpeechAudio> _recordings = Channel.CreateUnbounded<CapturedSpeechAudio>(
        new UnboundedChannelOptions
        {
            SingleReader = false,
            SingleWriter = false,
            AllowSynchronousContinuations = false
        });
    private readonly List<SpeechCaptureMode> _recordModes = [];
    private readonly List<TimeSpan?> _answerWindows = [];
    private int _recordCallCount;
    private int _pauseOnNextCancellation;

    internal QueuedSpeechCapture(object gate, TimeSpan recordDelay)
    {
        if (recordDelay < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(recordDelay), recordDelay, "Delay must be non-negative.");
        }

        _gate = gate;
        _recordDelay = recordDelay;
    }

    internal int RecordCallCount => Volatile.Read(ref _recordCallCount);

    internal IReadOnlyList<SpeechCaptureMode> RecordModes
    {
        get
        {
            lock (_gate)
            {
                return _recordModes.ToArray();
            }
        }
    }

    internal IReadOnlyList<TimeSpan?> AnswerWindows
    {
        get
        {
            lock (_gate)
            {
                return _answerWindows.ToArray();
            }
        }
    }

    internal ValueTask EnqueueRecordingAsync(CapturedSpeechAudio utterance)
        => _recordings.Writer.WriteAsync(utterance, CancellationToken.None);

    internal void ArmVoiceInputPauseOnNextCancellation()
        => Interlocked.Exchange(ref _pauseOnNextCancellation, 1);

    internal async Task<CapturedSpeechAudio> RecordAsync(
        SpeechCaptureMode captureMode,
        TimeSpan? initialSilenceTimeout,
        CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            _recordModes.Add(captureMode);
            _answerWindows.Add(initialSilenceTimeout);
        }

        try
        {
            if (_recordDelay > TimeSpan.Zero)
            {
                await Task.Delay(_recordDelay, cancellationToken).ConfigureAwait(false);
            }

            var utterance = initialSilenceTimeout is { } window
                ? await ReadWithinWindowAsync(window, cancellationToken).ConfigureAwait(false)
                : await _recordings.Reader.ReadAsync(cancellationToken).AsTask().ConfigureAwait(false);
            Interlocked.Increment(ref _recordCallCount);
            return utterance;
        }
        catch (OperationCanceledException) when (Interlocked.Exchange(ref _pauseOnNextCancellation, 0) == 1)
        {
            throw new VoiceInputPausedException();
        }
    }

    /// <summary>
    /// Begrenzt das Warten auf eine vorbereitete Aufnahme. Bleibt sie aus,
    /// simuliert <see cref="NoSpeechDetectedException"/> fehlende Sprache, damit
    /// ein zu knapp vorbereiteter Test nicht unbegrenzt auf weitere Aufnahmen wartet.
    /// </summary>
    private async Task<CapturedSpeechAudio> ReadWithinWindowAsync(
        TimeSpan window,
        CancellationToken cancellationToken)
    {
        using var windowExpired = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        windowExpired.CancelAfter(window);

        try
        {
            return await _recordings.Reader.ReadAsync(windowExpired.Token).AsTask().ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            // Der Fristablauf soll fehlende Sprache melden und nicht die vorgemerkte Eingabepause auslösen.
            throw new NoSpeechDetectedException();
        }
    }

    internal async Task WaitForRecordCallCountAsync(int expectedCount, TimeSpan timeout)
    {
        if (expectedCount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(expectedCount), expectedCount, "Expected count must be positive.");
        }

        using var cts = new CancellationTokenSource(timeout);

        while (!cts.IsCancellationRequested)
        {
            if (RecordCallCount >= expectedCount)
            {
                return;
            }

            try
            {
                await Task.Delay(TimeSpan.FromMilliseconds(10), cts.Token);
            }
            catch (OperationCanceledException) when (cts.IsCancellationRequested)
            {
                break;
            }
        }

        throw new TimeoutException($"Expected at least {expectedCount} RecordAsync call(s), but only observed {RecordCallCount}.");
    }
}
