using Google.Protobuf;
using Moq;
using Sprechen.Service.Application;
using SprechenProto = Sprechen.Proto;

namespace Sprechen.Service.Tests.Grpc.Endpoints;

internal static class GrpcRecognitionStreamTestData
{
    internal static SequenceAsyncStreamReader<SprechenProto.AudioChunk> CreatePcmRequestStream(
        SprechenProto.RecognitionProfile recognitionProfile = SprechenProto.RecognitionProfile.Unspecified)
    {
        var chunk = new SprechenProto.AudioChunk
        {
            Data = ByteString.CopyFrom(new byte[] { 0x1, 0x2 }),
            MimeType = SprechenProto.AudioMimeType.AudioPcm,
            LanguageCode = "de",
        };

        if (recognitionProfile != SprechenProto.RecognitionProfile.Unspecified)
        {
            chunk.RecognitionProfile = recognitionProfile;
        }

        return new SequenceAsyncStreamReader<SprechenProto.AudioChunk>([chunk]);
    }

    internal static Mock<IConversationalSpeechToTextService> CreatePcmConversationProvider(
        IAsyncEnumerable<SpeechConversationEvent> feed)
    {
        var language = new Mock<IConversationalSpeechToTextService>(MockBehavior.Strict);
        language.Setup(service => service.StreamConversationAsync(
                It.IsAny<IAsyncEnumerable<byte[]>>(),
                AudioMimeType.Pcm,
                It.IsAny<CancellationToken>(),
                "de"))
            .Returns(feed);
        return language;
    }

    internal static async IAsyncEnumerable<SpeechConversationEvent> StreamConversationResults(
        params SpeechConversationEvent[] results)
    {
        foreach (var result in results)
        {
            await Task.Yield();
            yield return result;
        }
    }

    internal static async IAsyncEnumerable<SpeechConversationEvent> CancelledConversationFeed(
        CancellationTokenSource cancellationTokenSource)
    {
        ArgumentNullException.ThrowIfNull(cancellationTokenSource);

        await Task.Yield();
        cancellationTokenSource.Cancel();
        ThrowCancellation();
        yield break;
    }

    private static void ThrowCancellation()
        => throw new OperationCanceledException();
}
