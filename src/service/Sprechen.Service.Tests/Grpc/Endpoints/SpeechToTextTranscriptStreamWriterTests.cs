using Grpc.Core;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Sprechen.Proto.Transport;
using Sprechen.Service.Grpc;
using Sprechen.Service.Tests.Grpc;
using Sprechen.Service.Tests.TestDoubles;
using Xunit;
using SprechenProto = Sprechen.Proto;

namespace Sprechen.Service.Tests.Grpc.Endpoints;

[Collection(SpeechRecognitionTelemetryCollection.Name)]
public sealed class SpeechToTextTranscriptStreamWriterTests
{
    [Fact]
    public async Task WriteAsync_WhenNoTranscriptWritesEmptyTranscript()
    {
        var logger = new RecordingLogger<SpeechGrpcService>();
        var sut = CreateSut(logger);
        var writer = new RecordingServerStreamWriter<SprechenProto.SpeechTranscript>();

        var count = await sut.WriteAsync(
            ConversationEvents(new SpeechConversationCompletedEvent()),
            writer,
            (AudioMimeType.Pcm, "de"),
            SpeechProvider.Deepgram,
            "correlation",
            "trace",
            CancellationToken.None);

        Assert.Equal(0, count);
        var transcript = Assert.Single(writer.Items);
        Assert.Equal(string.Empty, transcript.Text);
        var entry = Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Debug, entry.Level);
        Assert.Equal(
            "SpeechToTextStream completed with empty transcript (provider=Deepgram, languageCode=de, mimeType=Pcm, clientCorrelationId=correlation, traceId=trace).",
            entry.Message);
    }

    [Fact]
    public async Task WriteAsync_WhenProviderFailedThrowsStableProviderFailure()
    {
        var sut = CreateSut(NullLogger<SpeechGrpcService>.Instance);

        var ex = await Assert.ThrowsAsync<RpcException>(() =>
            sut.WriteAsync(
                ConversationEvents(new SpeechConversationFailedEvent("provider", "boom")),
                new RecordingServerStreamWriter<SprechenProto.SpeechTranscript>(),
                (AudioMimeType.Pcm, "de"),
                SpeechProvider.Deepgram,
                "correlation",
                "trace",
                CancellationToken.None));

        Assert.Equal(StatusCode.Internal, ex.StatusCode);
        Assert.True(SprechenGrpcErrorMetadata.TryGetErrorCode(ex, out var errorCode));
        Assert.Equal(SprechenProto.SprechenErrorCode.ProviderFailure, errorCode);
    }

    private static SpeechToTextTranscriptStreamWriter CreateSut(ILogger<SpeechGrpcService> logger)
    {
        return new SpeechToTextTranscriptStreamWriter(
            GrpcRecognitionEndpointTestFactory.CreateDiagnosticsEmitter(),
            new SpeechGrpcLog(logger));
    }

    private static async IAsyncEnumerable<SpeechConversationEvent> ConversationEvents(params SpeechConversationEvent[] events)
    {
        foreach (var conversationEvent in events)
        {
            await Task.Yield();
            yield return conversationEvent;
        }
    }
}
