using System.Threading.Channels;

namespace Sprechen.Speech.Runtime.Tests.TestDoubles;

internal sealed class ScriptedSpeechCapture
{
    private readonly object _gate;
    private readonly Channel<Func<CancellationToken, Task<CapturedSpeechAudio>>> _recordSteps =
        Channel.CreateUnbounded<Func<CancellationToken, Task<CapturedSpeechAudio>>>(
            new UnboundedChannelOptions
            {
                SingleReader = true,
                SingleWriter = false,
                AllowSynchronousContinuations = false
            });

    private readonly List<SpeechCaptureMode> _recordModes = [];
    private readonly List<TimeSpan?> _initialSilenceTimeouts = [];
    private readonly List<SampleCursor?> _startCursors = [];
    private int _recordCallCount;

    internal ScriptedSpeechCapture(object gate)
    {
        _gate = gate;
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

    internal IReadOnlyList<TimeSpan?> InitialSilenceTimeouts
    {
        get
        {
            lock (_gate)
            {
                return _initialSilenceTimeouts.ToArray();
            }
        }
    }

    internal SampleCursor? LiveCaptureCursor { get; set; } = new SampleCursor(11);

    internal IReadOnlyList<SampleCursor?> StartCursors
    {
        get
        {
            lock (_gate)
            {
                return _startCursors.ToArray();
            }
        }
    }

    internal ValueTask EnqueueRecordStepAsync(Func<CancellationToken, Task<CapturedSpeechAudio>> step)
    {
        ArgumentNullException.ThrowIfNull(step);
        return _recordSteps.Writer.WriteAsync(step, CancellationToken.None);
    }

    internal Task<CapturedSpeechAudio> RecordFromCursorAsync(
        SpeechCaptureMode captureMode,
        TimeSpan initialSilenceTimeout,
        SampleCursor startCursor,
        CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            _startCursors.Add(startCursor);
        }

        return RecordAsync(captureMode, initialSilenceTimeout, cancellationToken);
    }

    internal async Task<CapturedSpeechAudio> RecordAsync(
        SpeechCaptureMode captureMode,
        TimeSpan? initialSilenceTimeout,
        CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _recordCallCount);
        lock (_gate)
        {
            _recordModes.Add(captureMode);
            _initialSilenceTimeouts.Add(initialSilenceTimeout);
        }

        try
        {
            // Ohne vorbereiteten Aufnahmeschritt innerhalb der Frist wird fehlende Sprache gemeldet.
            var readTask = _recordSteps.Reader.ReadAsync(cancellationToken).AsTask();
            var step = initialSilenceTimeout.HasValue
                ? await readTask.WaitAsync(initialSilenceTimeout.Value, cancellationToken).ConfigureAwait(false)
                : await readTask.ConfigureAwait(false);
            return await step(cancellationToken).ConfigureAwait(false);
        }
        catch (TimeoutException)
        {
            throw new NoSpeechDetectedException();
        }
    }
}
