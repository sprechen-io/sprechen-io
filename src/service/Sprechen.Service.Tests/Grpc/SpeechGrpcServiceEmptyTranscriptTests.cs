using Moq;
using Sprechen.Service.Tests.Grpc.Endpoints;
using Xunit;
using static Sprechen.Service.Tests.Grpc.Endpoints.GrpcRecognitionStreamTestData;
using SprechenProto = Sprechen.Proto;

namespace Sprechen.Service.Tests.Grpc;

[Collection(SpeechRecognitionTelemetryCollection.Name)]
public sealed class SpeechGrpcServiceEmptyTranscriptTests
{
    [Fact]
    public async Task SpeechToText_WhenProviderReturnsNoTranscript_ReturnsEmptyTranscript()
    {
        var language = new Mock<ISpeechService>();
        SetupPcmTranscription(language)
            .ReturnsAsync(new SpeechTranscript(string.Empty, null));

        var service = SpeechGrpcServiceTestFactory.Create(
            language.Object, GrpcEndpointTestFactory.CreateSupportedLanguages().Object);
        var measurements = new List<(long Value, Dictionary<string, object?> Tags)>();
        using var meterListener = EmptyTranscriptMeterListener.Start(measurements);

        var requestStream = CreatePcmRequestStream(audio: [0x1]);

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
        SetupPcmConversation(language)
            .Returns(EmptyConversationFeed());

        var service = SpeechGrpcServiceTestFactory.Create(
            language.Object, GrpcEndpointTestFactory.CreateSupportedLanguages().Object);
        var measurements = new List<(long Value, Dictionary<string, object?> Tags)>();
        using var meterListener = EmptyTranscriptMeterListener.Start(measurements);

        var requestStream = CreatePcmRequestStream();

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

    private static async IAsyncEnumerable<SpeechConversationEvent> EmptyConversationFeed()
    {
        await Task.Yield();
        yield break;
    }
}
