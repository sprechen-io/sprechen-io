using Grpc.Core;
using Moq;
using Sprechen.Service.Grpc;
using Sprechen.Service.Tests.Grpc.Endpoints;
using Xunit;
using SprechenProto = Sprechen.Proto;

namespace Sprechen.Service.Tests.Grpc;

[Collection(SpeechRecognitionTelemetryCollection.Name)]
public sealed class SpeechGrpcServiceSynthesisProviderErrorTests
{
    [Fact]
    public async Task TextToSpeechToStream_WhenProviderThrowsRpcException_WrapsAsProviderFailure()
    {
        var providerFailure = new RpcException(new Status(StatusCode.NotFound, "models/not-found"));

        var service = CreateService(ThrowingSynthesis(providerFailure));

        var request = new SprechenProto.TextRequest
        {
            Text = "hi",
            LanguageCode = "de",
            DesiredMimeType = SprechenProto.AudioMimeType.AudioPcm
        };

        var ex = await Assert.ThrowsAsync<RpcException>(() =>
            service.TextToSpeechToStream(
                request,
                new RecordingServerStreamWriter<SprechenProto.AudioResponse>(),
                GrpcEndpointTestFactory.CreateContext("TextToSpeechToStream")));

        Assert.Equal(StatusCode.Internal, ex.StatusCode);
        SpeechGrpcErrorAssertions.AssertErrorCode(ex, SprechenProto.SprechenErrorCode.ProviderFailure);
    }

    [Fact]
    public async Task TextToSpeechToStream_WhenProviderRateLimited_ReturnsCodedResourceExhausted()
    {
        var rateLimited = new SpeechProviderRateLimitedException("Deepgram", "TextToSpeechToStream");

        var service = CreateService(ThrowingSynthesis(rateLimited));

        var request = new SprechenProto.TextRequest
        {
            Text = "hi",
            LanguageCode = "de",
            DesiredMimeType = SprechenProto.AudioMimeType.AudioPcm
        };

        var ex = await Assert.ThrowsAsync<RpcException>(() =>
            service.TextToSpeechToStream(
                request,
                new RecordingServerStreamWriter<SprechenProto.AudioResponse>(),
                GrpcEndpointTestFactory.CreateContext("TextToSpeechToStream")));

        Assert.Equal(StatusCode.ResourceExhausted, ex.StatusCode);
        SpeechGrpcErrorAssertions.AssertErrorCode(ex, SprechenProto.SprechenErrorCode.ProviderRateLimited);
    }

    [Fact]
    public async Task TextToSpeechToStream_WhenProviderReturnsNoAudio_ReturnsCodedProviderFailure()
    {
        var service = CreateService(EmptySynthesis());

        var request = new SprechenProto.TextRequest
        {
            Text = "hi",
            LanguageCode = "de",
            DesiredMimeType = SprechenProto.AudioMimeType.AudioPcm
        };

        var ex = await Assert.ThrowsAsync<RpcException>(() =>
            service.TextToSpeechToStream(
                request,
                new RecordingServerStreamWriter<SprechenProto.AudioResponse>(),
                GrpcEndpointTestFactory.CreateContext("TextToSpeechToStream")));

        Assert.Equal(StatusCode.Internal, ex.StatusCode);
        SpeechGrpcErrorAssertions.AssertErrorCode(ex, SprechenProto.SprechenErrorCode.ProviderFailure);
    }

    private static SpeechGrpcService CreateService(IAsyncEnumerable<AudioSynthesisChunk> synthesis)
    {
        var language = new Mock<ISpeechService>();
        language.Setup(s => s.SynthesizeAsync(
                "hi",
                AudioMimeType.Pcm,
                It.IsAny<float>(),
                "de",
                It.IsAny<TextToSpeechPolitenessLevel>(),
                It.IsAny<CancellationToken>()))
            .Returns(synthesis);

        return SpeechGrpcServiceTestFactory.Create(
            language.Object, GrpcEndpointTestFactory.CreateSupportedLanguages().Object);
    }

    private static async IAsyncEnumerable<AudioSynthesisChunk> ThrowingSynthesis(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);

        await Task.Yield();
        yield return new AudioSynthesisChunk(Array.Empty<byte>(), AudioMimeType.Pcm);
        throw exception;
    }

    private static async IAsyncEnumerable<AudioSynthesisChunk> EmptySynthesis()
    {
        await Task.Yield();
        yield break;
    }
}
