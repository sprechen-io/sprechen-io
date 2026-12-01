using Grpc.Core;
using Sprechen.Proto.Transport;
using Sprechen.Tests.TestDoubles;
using Sprechen.Web.HostSupport.Grpc.Adapter;
using Sprechen.Web.HostSupport.Tests.TestDoubles;
using Xunit;
using static Sprechen.Web.HostSupport.Tests.Grpc.SpeechProxyTestCall;
using SprechenProto = Sprechen.Proto;

namespace Sprechen.Web.HostSupport.Tests.Grpc;

[Collection(nameof(SpeechProxyServiceTests))]
public sealed class SpeechProxyConversationTests
{
    [Fact]
    public async Task SpeechToConversationStream_ForwardsConversationEventsAndRequests()
    {
        var requestWriter = new CollectingClientStreamWriter<SprechenProto.AudioChunk>();
        var backend = CreateBackend(
            requestWriter,
            () => SequenceAsyncStreamReader<SprechenProto.SpeechConversationEventMessage>.IgnoringCancellation(
            [
                new SprechenProto.SpeechConversationEventMessage
                {
                    TranscriptFinalized = new SprechenProto.SpeechConversationTranscriptFinalized
                    {
                        Text = "ok"
                    }
                },
                new SprechenProto.SpeechConversationEventMessage
                {
                    LanguageLocked = new SprechenProto.SpeechConversationLanguageLocked
                    {
                        LanguageCode = "de"
                    }
                }
            ]));

        var logger = new RecordingLogger<SpeechProxyService>();
        var proxy = new SpeechProxyService(backend, logger);
        var requestStream = CreateAudioRequestStream();
        var responseWriter = new RecordingServerStreamWriter<SprechenProto.SpeechConversationEventMessage>();
        var requestHeaders = new Metadata
        {
            { SprechenGrpcCorrelationMetadata.CorrelationIdHeaderName, "corr-123" }
        };

        await proxy.SpeechToConversationStream(
            requestStream,
            responseWriter,
            CreateContext("SpeechToConversationStream", CancellationToken.None, requestHeaders));

        Assert.Single(requestWriter.Messages);
        Assert.Equal("de", requestWriter.Messages[0].LanguageCode);
        Assert.True(SprechenGrpcCorrelationMetadata.TryGetCorrelationId(backend.LastSpeechToConversationStreamHeaders, out var correlationId));
        Assert.Equal("corr-123", correlationId);
        Assert.Collection(
            responseWriter.Items,
            item => Assert.Equal("ok", item.TranscriptFinalized.Text),
            item => Assert.Equal("de", item.LanguageLocked.LanguageCode));
        Assert.Contains(
            logger.Entries,
            entry => entry.Message.Contains("Proxy SpeechToConversationStream started", StringComparison.Ordinal)
                && entry.Message.Contains("corr-123", StringComparison.Ordinal));
        Assert.Contains(
            logger.Entries,
            entry => entry.Message.Contains("Proxy SpeechToConversationStream completed", StringComparison.Ordinal)
                && entry.Message.Contains("corr-123", StringComparison.Ordinal));
    }

    [Fact]
    public async Task SpeechToConversationStream_WhenBackendResponseIsCancelled_LogsCancellationStage()
    {
        var requestWriter = new CollectingClientStreamWriter<SprechenProto.AudioChunk>();
        var cancelled = new RpcException(new Status(StatusCode.Cancelled, "cancelled"));
        var backend = CreateBackend(
            requestWriter,
            () => SequenceAsyncStreamReader<SprechenProto.SpeechConversationEventMessage>.IgnoringCancellation(
                Array.Empty<SprechenProto.SpeechConversationEventMessage>(),
                exceptionAfterItems: cancelled));

        var logger = new RecordingLogger<SpeechProxyService>();
        var proxy = new SpeechProxyService(backend, logger);
        var requestStream = CreateAudioRequestStream();
        var responseWriter = new RecordingServerStreamWriter<SprechenProto.SpeechConversationEventMessage>();

        await proxy.SpeechToConversationStream(requestStream, responseWriter, CreateContext("SpeechToConversationStream"));

        Assert.Contains(
            logger.Entries,
            entry => entry.Message.Contains("canceled at stage proxy-response-stream", StringComparison.Ordinal)
                && entry.Message.Contains("SpeechToConversationStream", StringComparison.Ordinal));
    }

    private static FakeLanguageClient CreateBackend(
        IClientStreamWriter<SprechenProto.AudioChunk> requestWriter,
        Func<IAsyncStreamReader<SprechenProto.SpeechConversationEventMessage>> createResponseStream) =>
        new(
            textToSpeechToStream: null,
            speechToConversationStream: _ => CreateDuplexCall(requestWriter, createResponseStream()));
}
