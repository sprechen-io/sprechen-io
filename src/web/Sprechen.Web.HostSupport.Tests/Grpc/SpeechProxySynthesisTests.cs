using Google.Protobuf;
using Grpc.Core;
using Microsoft.Extensions.Logging.Abstractions;
using Sprechen.Proto.Transport;
using Sprechen.Web.HostSupport.Grpc.Adapter;
using Sprechen.Web.HostSupport.Tests.TestDoubles;
using Xunit;
using static Sprechen.Web.HostSupport.Tests.Grpc.SpeechProxyTestCall;
using SprechenProto = Sprechen.Proto;

namespace Sprechen.Web.HostSupport.Tests.Grpc;

[Collection(nameof(SpeechProxyServiceTests))]
public sealed class SpeechProxySynthesisTests
{
    [Fact]
    public async Task TextToSpeechToStream_BackendCancelled_DoesNotThrow()
    {
        var chunk = CreateAudioChunk();

        var cancelled = new RpcException(new Status(StatusCode.Cancelled, "Call canceled by the client."));

        var backend = CreateBackend(
            new[] { chunk },
            exceptionAfterItems: cancelled);

        var logger = new RecordingLogger<SpeechProxyService>();
        var proxy = new SpeechProxyService(backend, logger);
        var responseWriter = new RecordingServerStreamWriter<SprechenProto.AudioResponse>();
        var context = CreateContext("TextToSpeechToStream");

        var request = CreateTextRequest("hi");

        await proxy.TextToSpeechToStream(request, responseWriter, context);

        var response = Assert.Single(responseWriter.Items);
        Assert.Equal(SprechenProto.AudioMimeType.AudioPcm, response.MimeType);
        Assert.Equal(24_000, response.SampleRateHz);
        Assert.Equal(new byte[] { 0x1, 0x2 }, response.Data.ToByteArray());
    }

    [Fact]
    public async Task TextToSpeechToStream_ClientDisconnectDuringWrite_DoesNotThrow()
    {
        using var cancellationSource = new CancellationTokenSource();
        cancellationSource.Cancel();

        var chunk = CreateAudioChunk();

        var backend = CreateBackend(new[] { chunk });

        var logger = new RecordingLogger<SpeechProxyService>();
        var proxy = new SpeechProxyService(backend, logger);
        var responseWriter = new ThrowingServerStreamWriter<SprechenProto.AudioResponse>();
        var context = CreateContext("TextToSpeechToStream", cancellationSource.Token);

        var request = CreateTextRequest("hi");

        await proxy.TextToSpeechToStream(request, responseWriter, context);
    }

    [Fact]
    public async Task TextToSpeechToStream_WriteFailsWithoutCancellation_Throws()
    {
        var chunk = CreateAudioChunk();

        var backend = CreateBackend(new[] { chunk });

        var proxy = new SpeechProxyService(backend, NullLogger<SpeechProxyService>.Instance);
        var responseWriter = new ThrowingServerStreamWriter<SprechenProto.AudioResponse>();
        var context = CreateContext("TextToSpeechToStream");

        var request = CreateTextRequest("hi");

        await Assert.ThrowsAsync<InvalidOperationException>(() => proxy.TextToSpeechToStream(request, responseWriter, context));
    }

    [Fact]
    public async Task TextToSpeechToStream_BackendCodedError_PropagatesErrorCode()
    {
        var backendError = CreateTextRequiredError();

        var backend = CreateBackend(
            Array.Empty<SprechenProto.AudioResponse>(),
            exceptionAfterItems: backendError);

        var proxy = new SpeechProxyService(backend, NullLogger<SpeechProxyService>.Instance);
        var responseWriter = new RecordingServerStreamWriter<SprechenProto.AudioResponse>();
        var context = CreateContext("TextToSpeechToStream");

        var request = CreateTextRequest(" ");

        var ex = await Assert.ThrowsAsync<RpcException>(() => proxy.TextToSpeechToStream(request, responseWriter, context));

        Assert.Equal(StatusCode.InvalidArgument, ex.StatusCode);
        Assert.True(SprechenGrpcErrorMetadata.TryGetErrorCode(ex, out var code));
        Assert.Equal(SprechenProto.SprechenErrorCode.TextRequired, code);
    }

    [Fact]
    public async Task TextToSpeechToStream_BackendCodedError_CopiesErrorCodeOntoResponseTrailers()
    {

        // Der Test ruft den Proxy direkt auf; ein Transport bis zum Browser wird hier nicht ausgeführt.
        var backendError = CreateTextRequiredError();

        var backend = CreateBackend(
            Array.Empty<SprechenProto.AudioResponse>(),
            exceptionAfterItems: backendError);

        var proxy = new SpeechProxyService(backend, NullLogger<SpeechProxyService>.Instance);
        var responseWriter = new RecordingServerStreamWriter<SprechenProto.AudioResponse>();
        var context = CreateContext("TextToSpeechToStream");
        var request = CreateTextRequest(" ");

        await Assert.ThrowsAsync<RpcException>(() => proxy.TextToSpeechToStream(request, responseWriter, context));

        Assert.True(
            SprechenGrpcErrorMetadata.TryGetErrorCode(context.ResponseTrailers, out var trailerCode),
            "Expected the proxy to copy the backend error code onto context.ResponseTrailers (the wire-visible channel).");
        Assert.Equal(SprechenProto.SprechenErrorCode.TextRequired, trailerCode);
    }

    [Fact]
    public async Task TextToSpeechToStream_BackendReturnsNoAudio_ThrowsCodedProviderFailure()
    {
        var backend = CreateBackend(Array.Empty<SprechenProto.AudioResponse>());

        var proxy = new SpeechProxyService(backend, NullLogger<SpeechProxyService>.Instance);
        var responseWriter = new RecordingServerStreamWriter<SprechenProto.AudioResponse>();
        var context = CreateContext("TextToSpeechToStream");

        var request = CreateTextRequest("hi");

        var ex = await Assert.ThrowsAsync<RpcException>(() => proxy.TextToSpeechToStream(request, responseWriter, context));

        Assert.Equal(StatusCode.Internal, ex.StatusCode);
        Assert.True(SprechenGrpcErrorMetadata.TryGetErrorCode(ex, out var code));
        Assert.Equal(SprechenProto.SprechenErrorCode.ProviderFailure, code);
    }

    private static SprechenProto.AudioResponse CreateAudioChunk() => new()
    {
        MimeType = SprechenProto.AudioMimeType.AudioPcm,
        SampleRateHz = 24_000,
        Data = ByteString.CopyFrom(new byte[] { 0x1, 0x2 })
    };

    private static SprechenProto.TextRequest CreateTextRequest(string text) => new()
    {
        Text = text,
        LanguageCode = "de",
        DesiredMimeType = SprechenProto.AudioMimeType.AudioPcm
    };

    private static RpcException CreateTextRequiredError() => new(
        new Status(StatusCode.InvalidArgument, "Text is required."),
        SprechenGrpcErrorMetadata.CreateTrailers(SprechenProto.SprechenErrorCode.TextRequired));

    private static FakeLanguageClient CreateBackend(
        IReadOnlyList<SprechenProto.AudioResponse> chunks,
        RpcException? exceptionAfterItems = null)
    {
        return new FakeLanguageClient((_, _) => new AsyncServerStreamingCall<SprechenProto.AudioResponse>(
            new SequenceAsyncStreamReader<SprechenProto.AudioResponse>(chunks, exceptionAfterItems: exceptionAfterItems),
            Task.FromResult(new Metadata()),
            static () => new Status(StatusCode.OK, string.Empty),
            static () => new Metadata(),
            static () => { }));
    }
}
