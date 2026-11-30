using System.Globalization;
using System.Text;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal sealed class SessionEntryTimingTrace
{
    private readonly List<PhaseSample> _samples = new(capacity: 8);

    public void Note(string boundary, TimeSpan at)
    {
        ThreadPool.GetAvailableThreads(out var availableWorkers, out _);
        var sample = new PhaseSample(
            boundary,
            at,
            Environment.CurrentManagedThreadId,
            (ThreadPool.ThreadCount, availableWorkers),
            (GC.CollectionCount(0), GC.CollectionCount(1), GC.CollectionCount(2)),
            GC.GetTotalPauseDuration());
        lock (_samples)
        {
            _samples.Add(sample);
        }
    }

    public string Format(TimeSpan recordAt, TimeSpan firstTtsAt)
    {
        var trace = new StringBuilder();
        trace.AppendLine("Session-entry phase trace (elapsed from record call)");
        trace.AppendLine("Gaps include all work and scheduling between observed callbacks.");
        trace.AppendLine("ThreadPool and GC counters are process-wide snapshots.");
        lock (_samples)
        {
            foreach (var sample in _samples.Where(sample => sample.At >= recordAt && sample.At <= firstTtsAt))
            {
                var elapsed = (sample.At - recordAt).TotalMilliseconds;
                var (gen0, gen1, gen2) = sample.Collections;
                trace.Append(CultureInfo.InvariantCulture, $"  +{elapsed:F3} ms  {sample.Boundary} (thread={sample.ThreadId}");
                trace.Append(CultureInfo.InvariantCulture,
                    $", pool threads={sample.Pool.Threads}, available pool workers={sample.Pool.AvailableWorkers}");
                trace.AppendLine(CultureInfo.InvariantCulture,
                    $", GC collections gen0/1/2={gen0}/{gen1}/{gen2}, total GC pause={sample.GcPause.TotalMilliseconds:F3} ms)");
            }
        }

        return trace.ToString();
    }

    private readonly record struct PhaseSample(
        string Boundary,
        TimeSpan At,
        int ThreadId,
        (int Threads, int AvailableWorkers) Pool,
        (int Gen0, int Gen1, int Gen2) Collections,
        TimeSpan GcPause);
}
