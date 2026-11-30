using Google.Protobuf;
using Grpc.Core;
using Grpc.Core.Testing;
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
        new(new[]
        {
            new SprechenProto.AudioChunk
            {
                Data = ByteString.CopyFrom(new byte[] { 0x1 }),
                MimeType = SprechenProto.AudioMimeType.AudioPcm,
                LanguageCode = "de"
            }
        });
}
