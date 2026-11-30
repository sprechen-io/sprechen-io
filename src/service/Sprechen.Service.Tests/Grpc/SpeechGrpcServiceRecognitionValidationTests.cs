using Google.Protobuf;
using Grpc.Core;
using Moq;
using Sprechen.Service.Grpc;
using Sprechen.Service.Tests.Grpc.Endpoints;
using Sprechen.Tests.TestDoubles;
using Xunit;
using SprechenProto = Sprechen.Proto;

namespace Sprechen.Service.Tests.Grpc;

[Collection(SpeechRecognitionTelemetryCollection.Name)]
public sealed class SpeechGrpcServiceRecognitionValidationTests
{
    private readonly SpeechGrpcService _service = SpeechGrpcServiceTestFactory.Create(
        new Mock<ISpeechService>(MockBehavior.Strict).Object,
        GrpcEndpointTestFactory.CreateSupportedLanguages().Object);

    [Fact]
    public async Task SpeechToText_MissingAudioMimeType_ReturnsCodedInvalidArgument()
    {
        var requestStream = SequenceAsyncStreamReader<SprechenProto.AudioChunk>.IgnoringCancellation(new[]
        {
            new SprechenProto.AudioChunk { Data = ByteString.CopyFrom(new byte[] { 0x1 }), LanguageCode = "de" }
        });

        var ex = await Assert.ThrowsAsync<RpcException>(() =>
            _service.SpeechToText(requestStream, GrpcEndpointTestFactory.CreateContext("SpeechToText")));

        Assert.Equal(StatusCode.InvalidArgument, ex.StatusCode);
        SpeechGrpcErrorAssertions.AssertErrorCode(ex, SprechenProto.SprechenErrorCode.AudioInputMimeTypeRequired);
    }

    [Fact]
    public async Task SpeechToText_UnsupportedAudioMimeType_ReturnsCodedInvalidArgument()
    {
        var requestStream = SequenceAsyncStreamReader<SprechenProto.AudioChunk>.IgnoringCancellation(new[]
        {
            new SprechenProto.AudioChunk
            {
                Data = ByteString.CopyFrom(new byte[] { 0x1 }),
                MimeType = (SprechenProto.AudioMimeType)999,
                LanguageCode = "de"
            }
        });

        var ex = await Assert.ThrowsAsync<RpcException>(() =>
            _service.SpeechToText(requestStream, GrpcEndpointTestFactory.CreateContext("SpeechToText")));

        Assert.Equal(StatusCode.InvalidArgument, ex.StatusCode);
        SpeechGrpcErrorAssertions.AssertErrorCode(ex, SprechenProto.SprechenErrorCode.AudioInputMimeTypeUnsupported);
    }

    [Fact]
    public async Task SpeechToText_EmptyAudioStream_ReturnsCodedInvalidArgument()
    {
        var requestStream = SequenceAsyncStreamReader<SprechenProto.AudioChunk>.IgnoringCancellation(Array.Empty<SprechenProto.AudioChunk>());

        var ex = await Assert.ThrowsAsync<RpcException>(() =>
            _service.SpeechToText(requestStream, GrpcEndpointTestFactory.CreateContext("SpeechToText")));

        Assert.Equal(StatusCode.InvalidArgument, ex.StatusCode);
        SpeechGrpcErrorAssertions.AssertErrorCode(ex, SprechenProto.SprechenErrorCode.AudioInputMimeTypeRequired);
    }
}
