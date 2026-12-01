using Google.Protobuf;
using Grpc.Core;
using Grpc.Core.Testing;
using Sprechen.Proto.Transport;
using Sprechen.Tests.TestDoubles;
using Sprechen.Web.HostSupport.Grpc.Adapter;
using Sprechen.Web.HostSupport.Tests.TestDoubles;
using SprechenProto = Sprechen.Proto;

namespace Sprechen.Web.HostSupport.Tests.Grpc;

internal static class SpeechProxyTestCall
{
    internal static ServerCallContext CreateContext(string method)
    {
        return CreateContext(method, CancellationToken.None);
    }

    internal static ServerCallContext CreateContext(string method, CancellationToken cancellationToken) =>
        CreateContext(method, cancellationToken, new Metadata());

    internal static ServerCallContext CreateContext(string method, CancellationToken cancellationToken, Metadata requestHeaders) =>
        TestServerCallContext.Create(
            method,
            null,
            DateTime.UtcNow.AddMinutes(1),
            requestHeaders,
            cancellationToken,
            "127.0.0.1",
            null,
            null,
            _ => Task.CompletedTask,
            () => new WriteOptions(),
            _ => { }
        );

    internal static SequenceAsyncStreamReader<SprechenProto.AudioChunk> CreateAudioRequestStream() =>
        SequenceAsyncStreamReader<SprechenProto.AudioChunk>.IgnoringCancellation(new[]
        {
            new SprechenProto.AudioChunk
            {
                Data = ByteString.CopyFrom(new byte[] { 0x1 }),
                MimeType = SprechenProto.AudioMimeType.AudioPcm,
                LanguageCode = "de"
            }
        });

    internal static FakeLanguageClient CreateRecognitionBackend(Task<SprechenProto.SpeechTranscript> response) =>
        new(
            textToSpeechToStream: null,
            speechToText: _ => CreateRecognitionCall(new CollectingClientStreamWriter<SprechenProto.AudioChunk>(), response));

    internal static AsyncClientStreamingCall<SprechenProto.AudioChunk, SprechenProto.SpeechTranscript> CreateRecognitionCall(
        IClientStreamWriter<SprechenProto.AudioChunk> requestWriter,
        Task<SprechenProto.SpeechTranscript> response) =>
        new(
            requestWriter,
            response,
            Task.FromResult(new Metadata()),
            static () => new Status(StatusCode.OK, string.Empty),
            static () => new Metadata(),
            static () => { });

    internal static AsyncDuplexStreamingCall<SprechenProto.AudioChunk, TResponse> CreateDuplexCall<TResponse>(
        IClientStreamWriter<SprechenProto.AudioChunk> requestWriter,
        IAsyncStreamReader<TResponse> responseStream) =>
        new(
            requestWriter,
            responseStream,
            Task.FromResult(new Metadata()),
            static () => new Status(StatusCode.OK, string.Empty),
            static () => new Metadata(),
            static () => { });

    internal static async Task<RecordingLogger<SpeechProxyService>> ForwardAnnouncementAsync(
        string? announcementKind,
        bool abortAfterFirstChunk = false,
        string? sessionId = null)
    {
        var chunk = CreateAudioChunk();
        var backend = new FakeLanguageClient((_, _) => CreateTextToSpeechCall(
            [chunk],
            abortAfterFirstChunk
                ? new RpcException(new Status(StatusCode.Cancelled, "caller went away"))
                : null));
        var logger = new RecordingLogger<SpeechProxyService>();
        var proxy = new SpeechProxyService(backend, logger);

        var requestHeaders = new Metadata();
        if (announcementKind is not null)
        {
            requestHeaders.Add(SprechenGrpcAnnouncementMetadata.AnnouncementKindHeaderName, announcementKind);
        }

        if (sessionId is not null)
        {
            SprechenGrpcSessionMetadata.AddOrReplaceSessionId(requestHeaders, sessionId);
        }

        await proxy.TextToSpeechToStream(
            CreateTextRequest("hallo"),
            new RecordingServerStreamWriter<SprechenProto.AudioResponse>(),
            CreateContext("TextToSpeechToStream", CancellationToken.None, requestHeaders));

        return logger;
    }

    internal static SprechenProto.AudioResponse CreateAudioChunk(byte[]? data = null) => new()
    {
        MimeType = SprechenProto.AudioMimeType.AudioPcm,
        SampleRateHz = 24_000,
        Data = ByteString.CopyFrom(data ?? [0x1, 0x2])
    };

    internal static SprechenProto.TextRequest CreateTextRequest(string text) => new()
    {
        Text = text,
        LanguageCode = "de",
        DesiredMimeType = SprechenProto.AudioMimeType.AudioPcm
    };

    internal static AsyncServerStreamingCall<SprechenProto.AudioResponse> CreateTextToSpeechCall(
        IReadOnlyList<SprechenProto.AudioResponse> chunks,
        RpcException? exceptionAfterItems = null,
        Func<Status>? getStatus = null) =>
        new(
            SequenceAsyncStreamReader<SprechenProto.AudioResponse>.IgnoringCancellation(chunks, exceptionAfterItems),
            Task.FromResult(new Metadata()),
            getStatus ?? (static () => new Status(StatusCode.OK, string.Empty)),
            static () => new Metadata(),
            static () => { });
}
