using Moq;
using Sprechen.Service.Grpc;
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

        var service = CreateService(language.Object);
        using var meterListener = EmptyTranscriptMeterListener.Start(out var measurements);

        var requestStream = CreatePcmRequestStream(audio: [0x1]);

        var response = await service.SpeechToText(requestStream, GrpcEndpointTestFactory.CreateContext("SpeechToText"));

        AssertEmptyTranscript(response, measurements, "SpeechToText");
    }

    [Fact]
    public async Task SpeechToTextStream_WhenProviderReturnsNoTranscript_WritesEmptyTranscript()
    {
        var language = new Mock<ISpeechService>();
        SetupPcmConversation(language)
            .Returns(EmptyConversationFeed());

        var service = CreateService(language.Object);
        using var meterListener = EmptyTranscriptMeterListener.Start(out var measurements);

        var requestStream = CreatePcmRequestStream();

        var responseWriter = new RecordingServerStreamWriter<SprechenProto.SpeechTranscript>();

        await service.SpeechToTextStream(
            requestStream,
            responseWriter,
            GrpcEndpointTestFactory.CreateContext("SpeechToTextStream"));

        var response = Assert.Single(responseWriter.Items);
        AssertEmptyTranscript(response, measurements, "SpeechToTextStream");
    }

    private static SpeechGrpcService CreateService(ISpeechService language)
        => SpeechGrpcServiceTestFactory.Create(language, GrpcEndpointTestFactory.CreateSupportedLanguages().Object);

    private static void AssertEmptyTranscript(
        SprechenProto.SpeechTranscript response,
        List<(long Value, Dictionary<string, object?> Tags)> measurements,
        string operation)
    {
        Assert.Equal(string.Empty, response.Text);
        Assert.False(response.HasConfidence);
        Assert.Contains(
            measurements,
            measurement => measurement.Value == 1
                && Equals(measurement.Tags["operation"], operation)
                && Equals(measurement.Tags["language_code"], "de"));
    }

    private static async IAsyncEnumerable<SpeechConversationEvent> EmptyConversationFeed()
    {
        await Task.Yield();
        yield break;
    }
}
