using Grpc.Core;
using Moq;
using Sprechen.Service.Grpc;
using Sprechen.Service.Tests.Grpc.Endpoints;
using Xunit;
using static Sprechen.Service.Tests.Grpc.SpeechGrpcServiceSynthesisTestFixture;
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
        var request = CreateSynthesisRequest(text: " ");

        await AssertInvalidRequestAsync(request, SprechenProto.SprechenErrorCode.TextRequired);
    }

    [Fact]
    public async Task TextToSpeechToStream_MissingLanguageCode_ReturnsCodedInvalidArgument()
    {
        var request = CreateSynthesisRequest(languageCode: string.Empty);

        await AssertInvalidRequestAsync(request, SprechenProto.SprechenErrorCode.LanguageCodeRequired);
    }

    [Fact]
    public async Task TextToSpeechToStream_InvalidLanguageCode_ReturnsCodedInvalidArgument()
    {
        var request = CreateSynthesisRequest(languageCode: "german");

        await AssertInvalidRequestAsync(request, SprechenProto.SprechenErrorCode.LanguageCodeInvalid);
    }

    [Fact]
    public async Task TextToSpeechToStream_UnsupportedLanguageCode_ReturnsCodedInvalidArgument()
    {
        var request = CreateSynthesisRequest(languageCode: "fr");

        await AssertInvalidRequestAsync(request, SprechenProto.SprechenErrorCode.LanguageCodeUnsupported);
    }

    [Fact]
    public async Task TextToSpeechToStream_MissingDesiredMimeType_ReturnsCodedInvalidArgument()
    {
        var request = CreateSynthesisRequest(mimeType: SprechenProto.AudioMimeType.AudioMimeUnspecified);

        await AssertInvalidRequestAsync(request, SprechenProto.SprechenErrorCode.AudioOutputMimeTypeRequired);
    }

    [Fact]
    public async Task TextToSpeechToStream_UnsupportedDesiredMimeType_ReturnsCodedInvalidArgument()
    {
        var request = CreateSynthesisRequest(mimeType: (SprechenProto.AudioMimeType)999);

        await AssertInvalidRequestAsync(request, SprechenProto.SprechenErrorCode.AudioOutputMimeTypeUnsupported);
    }

    private async Task AssertInvalidRequestAsync(
        SprechenProto.TextRequest request,
        SprechenProto.SprechenErrorCode errorCode)
    {
        var ex = await Assert.ThrowsAsync<RpcException>(() => SynthesizeAsync(_service, request));

        Assert.Equal(StatusCode.InvalidArgument, ex.StatusCode);
        SpeechGrpcErrorAssertions.AssertErrorCode(ex, errorCode);
    }
}
