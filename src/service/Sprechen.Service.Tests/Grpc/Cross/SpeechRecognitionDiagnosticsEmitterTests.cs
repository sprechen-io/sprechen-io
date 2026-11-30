using Sprechen.Service.Grpc;
using Sprechen.Service.Tests.Grpc;
using Sprechen.Service.Tests.TestDoubles;
using Xunit;

namespace Sprechen.Service.Tests.Grpc.Cross;

[Collection(SpeechRecognitionTelemetryCollection.Name)]
public sealed class SpeechRecognitionDiagnosticsEmitterTests
{
    [Fact]
    public void RecordEmptyTranscript_IncrementsEmptyTranscriptMetric()
    {
        var emitter = new SpeechRecognitionDiagnosticsEmitter(
            Microsoft.Extensions.Options.Options.Create(new SpeechProviderOptions()));
        var measurements = new List<(long Value, Dictionary<string, object?> Tags)>();
        using var meterListener = EmptyTranscriptMeterListener.Start(measurements);

        emitter.RecordEmptyTranscript("SpeechToText", "de", AudioMimeType.Pcm);

        Assert.Contains(
            measurements,
            measurement => measurement.Value == 1
                && Equals(measurement.Tags["operation"], "SpeechToText")
                && Equals(measurement.Tags["language_code"], "de")
                && Equals(measurement.Tags["mime_type"], "Pcm"));
    }
}
