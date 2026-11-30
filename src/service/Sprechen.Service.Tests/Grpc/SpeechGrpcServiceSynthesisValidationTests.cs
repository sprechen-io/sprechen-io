using Grpc.Core;
using Moq;
using Sprechen.Service.Grpc;
using Sprechen.Service.Tests.Grpc.Endpoints;
using Xunit;
using SprechenProto = Sprechen.Proto;

namespace Sprechen.Service.Tests.Grpc;

[Collection(SpeechRecognitionTelemetryCollection.Name)]
public sealed class SpeechGrpcServiceSynthesisValidationTests
{
    private readonly SpeechGrpcService _service = SpeechGrpcServiceTestFactory.Create(
        new Mock<ISpeechService>(MockBehavior.Strict).Object,
        GrpcEndpointTestFactory.CreateSupportedLanguages().Object);

    [Fact]
    public async Task TextToSpeechToStream_MissingText_ReturnsCodedInvalidArgument()
    {
        var request = new SprechenProto.TextRequest
        {
            Text = " ",
            LanguageCode = "de",
            DesiredMimeType = SprechenProto.AudioMimeType.AudioPcm
        };

        var ex = await Assert.ThrowsAsync<RpcException>(() =>
            _service.TextToSpeechToStream(
                request,
                new RecordingServerStreamWriter<SprechenProto.AudioResponse>(),
                GrpcEndpointTestFactory.CreateContext("TextToSpeechToStream")));

        Assert.Equal(StatusCode.InvalidArgument, ex.StatusCode);
        SpeechGrpcErrorAssertions.AssertErrorCode(ex, SprechenProto.SprechenErrorCode.TextRequired);
    }

    [Fact]
    public async Task TextToSpeechToStream_MissingLanguageCode_ReturnsCodedInvalidArgument()
    {
        var request = new SprechenProto.TextRequest
        {
            Text = "hi",
            DesiredMimeType = SprechenProto.AudioMimeType.AudioPcm
        };

        var ex = await Assert.ThrowsAsync<RpcException>(() =>
            _service.TextToSpeechToStream(
                request,
                new RecordingServerStreamWriter<SprechenProto.AudioResponse>(),
                GrpcEndpointTestFactory.CreateContext("TextToSpeechToStream")));

        Assert.Equal(StatusCode.InvalidArgument, ex.StatusCode);
        SpeechGrpcErrorAssertions.AssertErrorCode(ex, SprechenProto.SprechenErrorCode.LanguageCodeRequired);
    }

    [Fact]
    public async Task TextToSpeechToStream_InvalidLanguageCode_ReturnsCodedInvalidArgument()
    {
        var request = new SprechenProto.TextRequest
        {
            Text = "hi",
            LanguageCode = "german",
            DesiredMimeType = SprechenProto.AudioMimeType.AudioPcm
        };

        var ex = await Assert.ThrowsAsync<RpcException>(() =>
            _service.TextToSpeechToStream(
                request,
                new RecordingServerStreamWriter<SprechenProto.AudioResponse>(),
                GrpcEndpointTestFactory.CreateContext("TextToSpeechToStream")));

        Assert.Equal(StatusCode.InvalidArgument, ex.StatusCode);
        SpeechGrpcErrorAssertions.AssertErrorCode(ex, SprechenProto.SprechenErrorCode.LanguageCodeInvalid);
    }

    [Fact]
    public async Task TextToSpeechToStream_UnsupportedLanguageCode_ReturnsCodedInvalidArgument()
    {
        var request = new SprechenProto.TextRequest
        {
            Text = "hi",
            LanguageCode = "fr",
            DesiredMimeType = SprechenProto.AudioMimeType.AudioPcm
        };

        var ex = await Assert.ThrowsAsync<RpcException>(() =>
            _service.TextToSpeechToStream(
                request,
                new RecordingServerStreamWriter<SprechenProto.AudioResponse>(),
                GrpcEndpointTestFactory.CreateContext("TextToSpeechToStream")));

        Assert.Equal(StatusCode.InvalidArgument, ex.StatusCode);
        SpeechGrpcErrorAssertions.AssertErrorCode(ex, SprechenProto.SprechenErrorCode.LanguageCodeUnsupported);
    }

    [Fact]
    public async Task TextToSpeechToStream_MissingDesiredMimeType_ReturnsCodedInvalidArgument()
    {
        var request = new SprechenProto.TextRequest
        {
            Text = "hi",
            LanguageCode = "de"
        };

        var ex = await Assert.ThrowsAsync<RpcException>(() =>
            _service.TextToSpeechToStream(
                request,
                new RecordingServerStreamWriter<SprechenProto.AudioResponse>(),
                GrpcEndpointTestFactory.CreateContext("TextToSpeechToStream")));

        Assert.Equal(StatusCode.InvalidArgument, ex.StatusCode);
        SpeechGrpcErrorAssertions.AssertErrorCode(ex, SprechenProto.SprechenErrorCode.AudioOutputMimeTypeRequired);
    }

    [Fact]
    public async Task TextToSpeechToStream_UnsupportedDesiredMimeType_ReturnsCodedInvalidArgument()
    {
        var request = new SprechenProto.TextRequest
        {
            Text = "hi",
            LanguageCode = "de",
            DesiredMimeType = (SprechenProto.AudioMimeType)999
        };

        var ex = await Assert.ThrowsAsync<RpcException>(() =>
            _service.TextToSpeechToStream(
                request,
                new RecordingServerStreamWriter<SprechenProto.AudioResponse>(),
                GrpcEndpointTestFactory.CreateContext("TextToSpeechToStream")));

        Assert.Equal(StatusCode.InvalidArgument, ex.StatusCode);
        SpeechGrpcErrorAssertions.AssertErrorCode(ex, SprechenProto.SprechenErrorCode.AudioOutputMimeTypeUnsupported);
    }
}
