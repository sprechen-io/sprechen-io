using Google.Protobuf;
using Moq;
using Moq.Language.Flow;
using Sprechen.Service.Application;
using Sprechen.Tests.TestDoubles;
using SprechenProto = Sprechen.Proto;

namespace Sprechen.Service.Tests.Grpc.Endpoints;

internal static class GrpcRecognitionStreamTestData
{
    internal static SequenceAsyncStreamReader<SprechenProto.AudioChunk> CreatePcmRequestStream(
        SprechenProto.RecognitionProfile recognitionProfile = SprechenProto.RecognitionProfile.Unspecified,
        byte[]? audio = null)
        => CreateRequestStream(SprechenProto.AudioMimeType.AudioPcm, recognitionProfile: recognitionProfile, audio: audio);

    internal static SequenceAsyncStreamReader<SprechenProto.AudioChunk> CreateRequestStream(
        SprechenProto.AudioMimeType mimeType,
        bool diagnosticSession = false,
        SprechenProto.RecognitionProfile recognitionProfile = SprechenProto.RecognitionProfile.Unspecified,
        byte[]? audio = null)
    {
        var chunk = new SprechenProto.AudioChunk
        {
            Data = ByteString.CopyFrom(audio ?? [0x1, 0x2]),
            MimeType = mimeType,
            LanguageCode = "de",
        };

        if (recognitionProfile != SprechenProto.RecognitionProfile.Unspecified)
        {
            chunk.RecognitionProfile = recognitionProfile;
        }

        if (diagnosticSession)
        {
            chunk.DiagnosticSession = true;
        }

        return SequenceAsyncStreamReader<SprechenProto.AudioChunk>.IgnoringCancellation([chunk]);
    }

    internal static ISetup<TService, Task<SpeechTranscript>> SetupPcmTranscription<TService>(
        Mock<TService> language,
        string? correlationId = null,
        bool? isDiagnostic = false)
        where TService : class, ISpeechToTextService
        => language.Setup(service => service.TranscribeStreamingAsync(
            It.IsAny<IAsyncEnumerable<byte[]>>(),
            It.Is<SpeechTranscriptionRequest>(request =>
                request.Mime == AudioMimeType.Pcm
                && request.LanguageCode == "de"
                && (correlationId == null || request.ClientCorrelationId == correlationId)
                && (isDiagnostic == null || request.IsDiagnostic == isDiagnostic)),
            It.IsAny<CancellationToken>()));

    internal static ISetup<TService, IAsyncEnumerable<SpeechConversationEvent>> SetupPcmConversation<TService>(
        Mock<TService> language)
        where TService : class, IConversationalSpeechToTextService
        => language.Setup(service => service.StreamConversationAsync(
            It.IsAny<IAsyncEnumerable<byte[]>>(),
            AudioMimeType.Pcm,
            It.IsAny<CancellationToken>(),
            "de"));

    internal static Mock<IConversationalSpeechToTextService> CreatePcmConversationProvider(
        IAsyncEnumerable<SpeechConversationEvent> feed)
    {
        var language = new Mock<IConversationalSpeechToTextService>(MockBehavior.Strict);
        SetupPcmConversation(language).Returns(feed);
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
