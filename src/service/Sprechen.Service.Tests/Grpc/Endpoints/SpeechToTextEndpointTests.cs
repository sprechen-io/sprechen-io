using Grpc.Core;
using Moq;
using Sprechen.Proto.Transport;
using Sprechen.Service.Grpc;
using Xunit;
using static Sprechen.Service.Tests.Grpc.Endpoints.GrpcRecognitionStreamTestData;
using SprechenProto = Sprechen.Proto;

namespace Sprechen.Service.Tests.Grpc.Endpoints;

public sealed class SpeechToTextEndpointTests
{
    private readonly Mock<ISpeechToTextService> _language = new(MockBehavior.Strict);
    private readonly SpeechToTextEndpoint _endpoint;

    public SpeechToTextEndpointTests()
    {
        _endpoint = GrpcRecognitionEndpointTestFactory.CreateTextEndpoint(_language.Object);
    }

    [Fact]
    public async Task HandleAsync_WhenProviderReturnsTranscriptMapsResponse()
    {
        SetupPcmTranscription(_language)
            .ReturnsAsync(new SpeechTranscript("hallo", 82));

        var response = await HandlePcmAsync();

        Assert.Equal("hallo", response.Text);
        Assert.True(response.HasConfidence);
        Assert.Equal(82, response.Confidence);
        _language.VerifyAll();
    }

    [Theory]
    [InlineData(SprechenProto.AudioMimeType.AudioMp3)]
    [InlineData(SprechenProto.AudioMimeType.AudioWav)]
    [InlineData(SprechenProto.AudioMimeType.AudioOggOpus)]
    [InlineData(SprechenProto.AudioMimeType.AudioFlac)]
    [InlineData(SprechenProto.AudioMimeType.AudioWebmOpus)]
    public async Task HandleAsync_WhenMimeIsNotPcm_ReturnsStableUnsupportedCodeBeforeReachingProvider(
        SprechenProto.AudioMimeType protoMime)
    {
        // Der gRPC-Endpunkt muss die Eingabe vor einem Aufruf des Sprachdienstes ablehnen.
        var ex = await Assert.ThrowsAsync<RpcException>(async () =>
            await _endpoint.HandleAsync(
                CreateRequestStream(protoMime),
                GrpcEndpointTestFactory.CreateContext("SpeechToText")));

        Assert.Equal(StatusCode.InvalidArgument, ex.StatusCode);
        Assert.True(SprechenGrpcErrorMetadata.TryGetErrorCode(ex, out var errorCode));
        Assert.Equal(SprechenProto.SprechenErrorCode.AudioInputMimeTypeUnsupported, errorCode);
        _language.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task HandleAsync_WhenProviderThrowsInvalidOperation_MapsToProviderFailure()
    {
        SetupPcmTranscription(_language)
            .ThrowsAsync(new InvalidOperationException(
                "Deepgram live transcription failed."));

        var ex = await Assert.ThrowsAsync<RpcException>(HandlePcmAsync);

        Assert.True(SprechenGrpcErrorMetadata.TryGetErrorCode(ex, out var errorCode));
        Assert.Equal(SprechenProto.SprechenErrorCode.ProviderFailure, errorCode);
    }

    [Fact]
    public async Task HandleAsync_WhenProviderIsRateLimited_ReturnsCodedResourceExhausted()
    {
        SetupPcmTranscription(_language)
            .ThrowsAsync(new SpeechProviderRateLimitedException("Deepgram", "listen"));

        var exception = await Assert.ThrowsAsync<RpcException>(HandlePcmAsync);

        Assert.Equal(StatusCode.ResourceExhausted, exception.StatusCode);
        SpeechGrpcErrorAssertions.AssertErrorCode(exception, SprechenProto.SprechenErrorCode.ProviderRateLimited);
    }

    [Theory]
    [InlineData(false, "requestStream")]
    [InlineData(true, "context")]
    public async Task HandleAsync_WhenContextIsNull_ValidatesRequestStreamFirst(bool hasRequest, string parameterName)
    {
        var requestStream = hasRequest ? CreatePcmRequestStream() : null;

        await Assert.ThrowsAsync<ArgumentNullException>(parameterName, () =>
            _endpoint.HandleAsync(requestStream!, null!));
    }

    [Fact]
    public async Task HandleAsync_WhenRequestCarriesCorrelationId_ForwardsItToTheSpeechService()
    {
        // Die Korrelationskennung muss den Sprachdienst erreichen, um dessen Diagnose zuordnen zu können.
        SetupPcmTranscription(_language, correlationId: "turn-abc123")
            .ReturnsAsync(new SpeechTranscript("hallo", 82));
        var context = GrpcEndpointTestFactory.CreateContext(
            "SpeechToText",
            CancellationToken.None,
            new Metadata { { SprechenGrpcCorrelationMetadata.CorrelationIdHeaderName, "turn-abc123" } });

        var response = await _endpoint.HandleAsync(CreatePcmRequestStream(), context);

        Assert.Equal("hallo", response.Text);
        _language.VerifyAll();
    }

    [Fact]
    public async Task HandleAsync_WhenFirstChunkMarksDiagnosticSession_ForwardsTheMarkToTheSpeechService()
    {
        // Die Diagnosekennzeichnung muss aus dem ersten Audiosegment bis zum Sprachdienst gelangen.
        SetupPcmTranscription(_language, isDiagnostic: true)
            .ReturnsAsync(new SpeechTranscript("hallo", 82));

        await _endpoint.HandleAsync(
            CreateRequestStream(SprechenProto.AudioMimeType.AudioPcm, diagnosticSession: true),
            GrpcEndpointTestFactory.CreateContext("SpeechToText"));

        _language.VerifyAll();
    }

    [Fact]
    public async Task HandleAsync_WhenNoChunkMarksDiagnosticSession_ForwardsNotDiagnosticToTheSpeechService()
    {
        SetupPcmTranscription(_language, isDiagnostic: false)
            .ReturnsAsync(new SpeechTranscript("hallo", 82));

        await HandlePcmAsync();

        _language.VerifyAll();
    }

    private Task<SprechenProto.SpeechTranscript> HandlePcmAsync()
        => _endpoint.HandleAsync(CreatePcmRequestStream(), GrpcEndpointTestFactory.CreateContext("SpeechToText"));
}
