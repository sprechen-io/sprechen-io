using System.Diagnostics.Metrics;
using Google.Protobuf;
using Moq;
using Sprechen.Service.Tests.Grpc.Endpoints;
using Xunit;
using SprechenProto = Sprechen.Proto;

namespace Sprechen.Service.Tests.Grpc;

[Collection(SpeechRecognitionTelemetryCollection.Name)]
public sealed class SpeechGrpcServiceEmptyTranscriptTests
{
    [Fact]
    public async Task SpeechToText_WhenProviderReturnsNoTranscript_ReturnsEmptyTranscript()
    {
        var language = new Mock<ISpeechService>();
        language.Setup(s => s.TranscribeStreamingAsync(
                It.IsAny<IAsyncEnumerable<byte[]>>(),
                AudioMimeType.Pcm,
                It.IsAny<CancellationToken>(),
                "de",
                It.IsAny<RecognitionProfile>(),
                It.IsAny<SpeechKeyterms?>(),
                It.IsAny<string?>()))
            .ReturnsAsync(new SpeechTranscript(string.Empty, null));

        var service = SpeechGrpcServiceTestFactory.Create(
            language.Object, GrpcEndpointTestFactory.CreateSupportedLanguages().Object);
        var measurements = new List<(long Value, Dictionary<string, object?> Tags)>();
        using var meterListener = StartEmptyTranscriptMeterListener(measurements);

        var requestStream = new SequenceAsyncStreamReader<SprechenProto.AudioChunk>(new[]
        {
            new SprechenProto.AudioChunk
            {
                Data = ByteString.CopyFrom(new byte[] { 0x1 }),
                MimeType = SprechenProto.AudioMimeType.AudioPcm,
                LanguageCode = "de"
            }
        });

        var response = await service.SpeechToText(requestStream, GrpcEndpointTestFactory.CreateContext("SpeechToText"));

        Assert.Equal(string.Empty, response.Text);
        Assert.False(response.HasConfidence);
        Assert.Contains(
            measurements,
            measurement => measurement.Value == 1
                && Equals(measurement.Tags["operation"], "SpeechToText")
                && Equals(measurement.Tags["language_code"], "de"));
    }

    [Fact]
    public async Task SpeechToTextStream_WhenProviderReturnsNoTranscript_WritesEmptyTranscript()
    {
        var language = new Mock<ISpeechService>();
        language.Setup(s => s.StreamConversationAsync(
                It.IsAny<IAsyncEnumerable<byte[]>>(),
                AudioMimeType.Pcm,
                It.IsAny<CancellationToken>(),
                "de"))
            .Returns(EmptyConversationFeed());

        var service = SpeechGrpcServiceTestFactory.Create(
            language.Object, GrpcEndpointTestFactory.CreateSupportedLanguages().Object);
        var measurements = new List<(long Value, Dictionary<string, object?> Tags)>();
        using var meterListener = StartEmptyTranscriptMeterListener(measurements);

        var requestStream = new SequenceAsyncStreamReader<SprechenProto.AudioChunk>(new[]
        {
            new SprechenProto.AudioChunk
            {
                Data = ByteString.CopyFrom(new byte[] { 0x1 }),
                MimeType = SprechenProto.AudioMimeType.AudioPcm,
                LanguageCode = "de"
            }
        });

        var responseWriter = new RecordingServerStreamWriter<SprechenProto.SpeechTranscript>();

        await service.SpeechToTextStream(
            requestStream,
            responseWriter,
            GrpcEndpointTestFactory.CreateContext("SpeechToTextStream"));

        var response = Assert.Single(responseWriter.Items);
        Assert.Equal(string.Empty, response.Text);
        Assert.False(response.HasConfidence);
        Assert.Contains(
            measurements,
            measurement => measurement.Value == 1
                && Equals(measurement.Tags["operation"], "SpeechToTextStream")
                && Equals(measurement.Tags["language_code"], "de"));
    }

    private static MeterListener StartEmptyTranscriptMeterListener(List<(long Value, Dictionary<string, object?> Tags)> measurements)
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

    private static async IAsyncEnumerable<SpeechConversationEvent> EmptyConversationFeed()
    {
        await Task.Yield();
        yield break;
    }
}
