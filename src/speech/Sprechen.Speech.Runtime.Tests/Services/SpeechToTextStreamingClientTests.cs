using Bunit;
using Grpc.Core;
using Moq;
using Sprechen.Proto.Transport;
using Sprechen.Speech.Runtime.Tests.TestDoubles;
using static Sprechen.Speech.Runtime.Tests.Services.SpeechStreamingTestFixture;

namespace Sprechen.Speech.Runtime.Tests.Services;

public sealed class SpeechToTextStreamingClientTests : TestContext
{
    [Fact]
    public async Task StartAsync_WhenInvoked_CreatesLocalChunkSourceAndReturnsSession()
    {
        await using var chunkSource = CreatePcmChunkSource();
        var chunkSourceFactory = new FixedSpeechCaptureLocalSessionChunkSourceFactory(chunkSource);
        Metadata? capturedHeaders = null;

        var bargeIn = CreateBargeInHandler();
        var call = CreateFinalTranscriptCall();

        var transport = new SpeechGrpcClientTestTransport();
        transport.SetUpConversationStream()
            .Callback<Metadata?, DateTime?, CancellationToken>((headers, _, _) => capturedHeaders = headers)
            .Returns(call);

        var browserDebugConsole = await InMemoryBrowserDebugConsole.CreateEnabledAsync();
        var trace = CreateTrace(browserDebugConsole);

        var client = new SpeechToTextStreamingClient(chunkSourceFactory, bargeIn.Object, transport.Client.Object, trace);

        var session = await client.StartAsync("de", CancellationToken.None);

        Assert.IsType<SpeechToTextStreamingSession>(session);

        bargeIn.Verify(h => h.OnSpeechCaptureStartingAsync(It.IsAny<CancellationToken>()), Times.Once);
        Assert.Equal(1, chunkSourceFactory.CreateCallCount);
        transport.Client.VerifyAll();
        Assert.True(SprechenGrpcCorrelationMetadata.TryGetCorrelationId(capturedHeaders, out var correlationId));
        Assert.False(string.IsNullOrWhiteSpace(correlationId));

        chunkSource.PushChunk(new byte[] { 1, 2 });
        chunkSource.Complete();
        await session.StopAsync(CancellationToken.None);

        Assert.Contains(
            browserDebugConsole.Entries,
            entry => entry.Contains("speech-conversation: cid=", StringComparison.Ordinal)
                && entry.Contains("speech-to-conversation-stream started", StringComparison.Ordinal));
    }

    [Fact]
    public async Task StartAsync_WhenRemoteOpenFails_DisposesChunkSource()
    {
        await using var chunkSource = CreatePcmChunkSource();
        var chunkSourceFactory = new FixedSpeechCaptureLocalSessionChunkSourceFactory(chunkSource);

        var bargeIn = CreateBargeInHandler();

        var transport = new SpeechGrpcClientTestTransport();
        transport.SetUpConversationStream()
            .Throws(new InvalidOperationException("boom"));

        var browserDebugConsole = await InMemoryBrowserDebugConsole.CreateEnabledAsync();
        var trace = CreateTrace(browserDebugConsole);

        var client = new SpeechToTextStreamingClient(chunkSourceFactory, bargeIn.Object, transport.Client.Object, trace);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => client.StartAsync("de", CancellationToken.None));
        Assert.Contains("boom", exception.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(1, chunkSource.DisposeCallCount);
        Assert.Contains(
            browserDebugConsole.Entries,
            entry => entry.Contains("speech-conversation: cid=", StringComparison.Ordinal)
                && entry.Contains("speech-to-conversation-stream open failed", StringComparison.Ordinal));
    }
}
