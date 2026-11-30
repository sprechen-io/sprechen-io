using Grpc.Core;
using Xunit;
using static Sprechen.Service.Tests.Grpc.Endpoints.GrpcRecognitionEndpointTestFactory;
using static Sprechen.Service.Tests.Grpc.Endpoints.GrpcRecognitionStreamTestData;
using SprechenProto = Sprechen.Proto;

namespace Sprechen.Service.Tests.Grpc.Endpoints;

public sealed class SpeechToConversationStreamEndpointTests
{
    [Fact]
    public async Task HandleAsync_WhenStreamCompletesWritesConversationEvents()
    {
        var language = CreatePcmConversationProvider(StreamConversationResults(new SpeechConversationCompletedEvent()));
        var endpoint = CreateConversationStreamEndpoint(language.Object);
        var writer = new RecordingServerStreamWriter<SprechenProto.SpeechConversationEventMessage>();

        await endpoint.HandleAsync(
            CreatePcmRequestStream(),
            writer,
            GrpcEndpointTestFactory.CreateContext("SpeechToConversationStream"));

        var message = Assert.Single(writer.Items);
        Assert.NotNull(message.ConversationCompleted);
        language.VerifyAll();
    }

    [Fact]
    public async Task HandleAsync_WhenClientCancelsPropagatesCancellation()
    {
        using var cts = new CancellationTokenSource();
        var language = CreatePcmConversationProvider(CancelledConversationFeed(cts));
        var endpoint = CreateConversationStreamEndpoint(language.Object);

        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            endpoint.HandleAsync(
                CreatePcmRequestStream(),
                new RecordingServerStreamWriter<SprechenProto.SpeechConversationEventMessage>(),
                GrpcEndpointTestFactory.CreateContext("SpeechToConversationStream", cts.Token)));

        language.VerifyAll();
    }

    [Fact]
    public async Task HandleAsync_WhenProviderThrowsRpcExceptionMapsProviderFailure()
    {
        var providerFailure = new RpcException(new Status(StatusCode.NotFound, "provider missing"));
        var language = CreatePcmConversationProvider(ThrowingConversationFeed(providerFailure));
        var endpoint = CreateConversationStreamEndpoint(language.Object);

        var ex = await Assert.ThrowsAsync<RpcException>(() =>
            endpoint.HandleAsync(
                CreatePcmRequestStream(),
                new RecordingServerStreamWriter<SprechenProto.SpeechConversationEventMessage>(),
                GrpcEndpointTestFactory.CreateContext("SpeechToConversationStream")));

        Assert.Equal(StatusCode.Internal, ex.StatusCode);
        SpeechGrpcErrorAssertions.AssertErrorCode(ex, SprechenProto.SprechenErrorCode.ProviderFailure);
        language.VerifyAll();
    }

    private static async IAsyncEnumerable<SpeechConversationEvent> ThrowingConversationFeed(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);

        await Task.Yield();
        ThrowException(exception);
        yield break;
    }

    private static void ThrowException(Exception exception)
        => throw exception;
}
