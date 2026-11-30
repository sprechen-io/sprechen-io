using Grpc.Core;
using Xunit;
using static Sprechen.Service.Tests.Grpc.Endpoints.GrpcRecognitionEndpointTestFactory;
using static Sprechen.Service.Tests.Grpc.Endpoints.GrpcRecognitionStreamTestData;
using SprechenProto = Sprechen.Proto;

namespace Sprechen.Service.Tests.Grpc.Endpoints;

public sealed class SpeechToTextStreamEndpointTests
{
    [Fact]
    public async Task HandleAsync_WhenStreamCompletesWritesTranscripts()
    {
        var language = CreatePcmConversationProvider(StreamConversationResults(
            new SpeechConversationTranscriptFinalizedEvent("fertig", 91, null),
            new SpeechConversationCompletedEvent()));
        var endpoint = CreateTranscriptStreamEndpoint(language.Object);
        var writer = new RecordingServerStreamWriter<SprechenProto.SpeechTranscript>();

        await endpoint.HandleAsync(
            CreatePcmRequestStream(),
            writer,
            GrpcEndpointTestFactory.CreateContext("SpeechToTextStream"));

        var transcript = Assert.Single(writer.Items);
        Assert.Equal("fertig", transcript.Text);
        Assert.True(transcript.HasConfidence);
        Assert.Equal(91, transcript.Confidence);
        language.VerifyAll();
    }

    [Fact]
    public async Task HandleAsync_WhenClientCancelsPropagatesCancellation()
    {
        using var cts = new CancellationTokenSource();
        var language = CreatePcmConversationProvider(CancelledConversationFeed(cts));
        var endpoint = CreateTranscriptStreamEndpoint(language.Object);

        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            endpoint.HandleAsync(
                CreatePcmRequestStream(),
                new RecordingServerStreamWriter<SprechenProto.SpeechTranscript>(),
                GrpcEndpointTestFactory.CreateContext("SpeechToTextStream", cts.Token)));

        language.VerifyAll();
    }

    [Fact]
    public async Task HandleAsync_WhenProviderReportsFailureThrowsStableProviderFailure()
    {
        var language = CreatePcmConversationProvider(StreamConversationResults(new SpeechConversationFailedEvent("provider", "boom")));
        var endpoint = CreateTranscriptStreamEndpoint(language.Object);

        var ex = await Assert.ThrowsAsync<RpcException>(() =>
            endpoint.HandleAsync(
                CreatePcmRequestStream(),
                new RecordingServerStreamWriter<SprechenProto.SpeechTranscript>(),
                GrpcEndpointTestFactory.CreateContext("SpeechToTextStream")));

        Assert.Equal(StatusCode.Internal, ex.StatusCode);
        SpeechGrpcErrorAssertions.AssertErrorCode(ex, SprechenProto.SprechenErrorCode.ProviderFailure);
        language.VerifyAll();
    }
}
