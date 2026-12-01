using Google.Protobuf;
using Grpc.Core;
using Microsoft.Extensions.Logging;
using Moq;
using Sprechen.Proto.Transport;
using Sprechen.Service.Grpc;
using Sprechen.Service.Options;
using Sprechen.Service.Tests.Grpc.Endpoints;
using Sprechen.Service.Tests.TestDoubles;
using Xunit;
using SprechenProto = Sprechen.Proto;

namespace Sprechen.Service.Tests.Grpc;

public sealed class SpeechGrpcServiceConversationTests
{
    [Fact]
    public async Task SpeechToConversationStream_WhenClientStreamGoesIdle_CompletesConversationAfterGracefulInputFinalization()
    {
        var language = new Mock<ISpeechService>(MockBehavior.Strict);
        var supportedLanguages = GrpcEndpointTestFactory.CreateSupportedLanguages(includeEnglish: false);
        var requestStream = new ChannelAsyncStreamReader<SprechenProto.AudioChunk>();
        requestStream.Write(new SprechenProto.AudioChunk
        {
            Data = ByteString.CopyFrom(new byte[] { 0x1, 0x2 }),
            MimeType = SprechenProto.AudioMimeType.AudioPcm,
            LanguageCode = "de"
        });

        var observedChunks = new List<byte[]>();
        language.Setup(service => service.StreamConversationAsync(
                It.IsAny<IAsyncEnumerable<byte[]>>(),
                AudioMimeType.Pcm,
                It.IsAny<CancellationToken>(),
                "de",
                It.IsAny<RecognitionProfile>()))
            .Returns((IAsyncEnumerable<byte[]> chunks, AudioMimeType _, CancellationToken _, string? _, RecognitionProfile _) =>
                CaptureChunksAndComplete(chunks, observedChunks));

        var logger = new RecordingLogger<SpeechGrpcService>();
        var service = SpeechGrpcServiceTestFactory.Create(
            language.Object,
            supportedLanguages.Object,
            new ConversationStreamingOptions { ClientInactivityTimeoutMs = 30 },
            logger);
        var writer = new RecordingServerStreamWriter<SprechenProto.SpeechConversationEventMessage>();
        var requestHeaders = new Metadata
        {
            { SprechenGrpcCorrelationMetadata.CorrelationIdHeaderName, "corr-123" }
        };

        await service.SpeechToConversationStream(
            requestStream,
            writer,
            GrpcEndpointTestFactory.CreateContext("SpeechToConversationStream", CancellationToken.None, requestHeaders));

        var observedFrame = Assert.Single(observedChunks);
        Assert.Equal(new byte[] { 0x1, 0x2 }, observedFrame);

        var completedMessage = Assert.Single(writer.Items);
        Assert.NotNull(completedMessage.ConversationCompleted);
        VerifyLogContains(
            logger,
            LogLevel.Debug,
            "SpeechToConversationStream request started",
            "corr-123");
        VerifyLogContains(
            logger,
            LogLevel.Debug,
            "SpeechToConversationStream request completed",
            "InactivityTimeout",
            "corr-123");
        language.VerifyAll();
    }

    private static async IAsyncEnumerable<SpeechConversationEvent> CaptureChunksAndComplete(
        IAsyncEnumerable<byte[]> chunks,
        List<byte[]> observedChunks)
    {
        await foreach (var chunk in chunks)
        {
            observedChunks.Add(chunk);
        }

        yield return new SpeechConversationCompletedEvent();
    }

    private static void VerifyLogContains(
        RecordingLogger<SpeechGrpcService> logger,
        LogLevel level,
        params string[] requiredFragments)
    {
        Assert.Contains(
            logger.Entries,
            entry => entry.Level == level && ContainsAllFragments(entry.Message, requiredFragments));
    }

    private static bool ContainsAllFragments(string message, IReadOnlyList<string> requiredFragments)
    {
        return requiredFragments.All(fragment => message.Contains(fragment, StringComparison.Ordinal));
    }
}
