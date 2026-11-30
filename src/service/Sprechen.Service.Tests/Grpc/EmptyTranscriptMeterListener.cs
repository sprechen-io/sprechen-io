using System.Diagnostics.Metrics;

namespace Sprechen.Service.Tests.Grpc;

internal static class EmptyTranscriptMeterListener
{
    internal static MeterListener Start(List<(long Value, Dictionary<string, object?> Tags)> measurements)
    {
        var listener = new MeterListener();
        listener.InstrumentPublished = (instrument, meterListener) =>
        {
            if (string.Equals(instrument.Meter.Name, "Sprechen.Service.SpeechRecognition", StringComparison.Ordinal)
                && string.Equals(instrument.Name, "stt.empty_transcripts_total", StringComparison.Ordinal))
            {
                meterListener.EnableMeasurementEvents(instrument);
            }
        };
        listener.SetMeasurementEventCallback<long>((_, value, tags, _) =>
        {
            var copiedTags = new Dictionary<string, object?>(StringComparer.Ordinal);
            foreach (var tag in tags)
            {
                copiedTags[tag.Key] = tag.Value;
            }

            measurements.Add((value, copiedTags));
        });
        listener.Start();
        return listener;
    }
}
