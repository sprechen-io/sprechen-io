using global::Deepgram.Models.Speak.v2.WebSocket;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Sprechen.Service.Deepgram.Services;
using Xunit;
using static Sprechen.Service.Deepgram.Tests.Services.DeepgramTextToSpeechTestSetup;
using DeepgramSpeakWebSocketClient = global::Deepgram.Clients.Interfaces.v2.ISpeakWebSocketClient;

namespace Sprechen.Service.Deepgram.Tests.Services;

[Collection(nameof(DeepgramTextToSpeechAdapterTests))]
public sealed class DeepgramSpeakConnectionCleanupTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SynthesizeAsync_WhenConsumerStopsEarly_StopsAndClosesWebSocket(bool cancelCaller)
    {
        using var caller = new CancellationTokenSource();
        bool? cleanupWasCancelled = null;

        var wsClient = CreateClientWithUnflushedAudio();
        wsClient.Setup(c => c.Stop(It.IsAny<CancellationTokenSource>(), It.IsAny<bool>()))
            .Callback<CancellationTokenSource, bool>((source, _) => cleanupWasCancelled = source.IsCancellationRequested)
            .ReturnsAsync(true);
        wsClient.As<IDisposable>().Setup(c => c.Dispose());

        var factory = new DelegatingDeepgramSpeakWebSocketClientFactory(() => wsClient.Object);

        var adapter = CreateAdapter(new DeepgramOptions
        {
            ApiKey = "k",
            Endpoint = "https://api.eu.deepgram.com/"
        }, factory);

        var received = new List<AudioSynthesisChunk>();
        await foreach (var chunk in adapter.SynthesizeAsync("Hello", AudioMimeType.Pcm, "de", caller.Token))
        {
            received.Add(chunk);
            if (cancelCaller) caller.Cancel();
            break;
        }

        Assert.Single(received);
        Assert.False(cleanupWasCancelled);

        wsClient.Verify(c => c.Stop(It.IsAny<CancellationTokenSource>(), It.IsAny<bool>()), Times.Once);
        wsClient.As<IDisposable>().Verify(c => c.Dispose(), Times.Once);
        Assert.Equal(1, factory.CreateCalls);

        wsClient.VerifyAll();
    }

    [Fact]
    public async Task SynthesizeAsync_WhenStopThrowsNre_UsesSendCloseAndClosesWebSocket()
    {
        var wsClient = CreateClientWithUnflushedAudio();
        wsClient.Setup(c => c.Stop(It.IsAny<CancellationTokenSource>(), It.IsAny<bool>()))
            .Throws(new NullReferenceException("Deepgram stop bug"));
        wsClient.Setup(c => c.SendClose(It.IsAny<bool>(), It.IsAny<CancellationTokenSource>())).Returns(Task.CompletedTask);
        wsClient.As<IDisposable>().Setup(c => c.Dispose());

        var factory = new DelegatingDeepgramSpeakWebSocketClientFactory(() => wsClient.Object);

        var adapter = CreateAdapter(new DeepgramOptions
        {
            ApiKey = "k",
            Endpoint = "https://api.eu.deepgram.com/"
        }, factory);

        var received = new List<AudioSynthesisChunk>();
        await foreach (var chunk in adapter.SynthesizeAsync("Hello", AudioMimeType.Pcm, "de", CancellationToken.None))
        {
            received.Add(chunk);
            break;
        }

        Assert.Single(received);

        wsClient.Verify(c => c.Stop(It.IsAny<CancellationTokenSource>(), It.IsAny<bool>()), Times.Once);
        wsClient.Verify(c => c.SendClose(It.IsAny<bool>(), It.IsAny<CancellationTokenSource>()), Times.Once);
        wsClient.As<IDisposable>().Verify(c => c.Dispose(), Times.Once);
        Assert.Equal(1, factory.CreateCalls);

        wsClient.VerifyAll();
    }

    [Fact]
    public async Task CleanupAsync_PendingSendClose_CancelsPendingWorkAndDisposesWithoutSynchronousClose()
    {
        var pending = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var source = new CancellationTokenSource();
        using var registration = source.Token.Register(() => pending.TrySetCanceled(source.Token));
        var client = new Mock<DeepgramSpeakWebSocketClient>();
        client.Setup(x => x.SendClose(false, source)).Returns(pending.Task);
        client.As<IDisposable>().Setup(x => x.Dispose());
        try
        {
            await new DeepgramSpeakConnectionCleanup(NullLogger.Instance)
                .CleanupAsync(client.Object, source, true, true, CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(4));
            Assert.True(source.IsCancellationRequested);
            Assert.True(pending.Task.IsCanceled);
            client.As<IDisposable>().Verify(x => x.Dispose(), Times.Once);
            client.Verify(x => x.Close(It.IsAny<bool>()), Times.Never);
        }
        finally
        {
            source.Cancel();
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CleanupAsync_ProtocolAndDisposalFail_DoesNotMaskTheOriginalStreamOutcome(bool callerCancelled)
    {
        using var caller = new CancellationTokenSource();
        using var source = new CancellationTokenSource();
        if (callerCancelled) caller.Cancel();
        var client = new Mock<DeepgramSpeakWebSocketClient>();
        client.Setup(x => x.Stop(source, false)).ThrowsAsync(new TimeoutException("Synthetic stop timeout"));
        client.Setup(x => x.SendClose(false, source))
            .ThrowsAsync(callerCancelled ? new OperationCanceledException(caller.Token) : new IOException("Synthetic close failure"));
        client.As<IDisposable>().Setup(x => x.Dispose()).Throws(new InvalidOperationException("Synthetic disposal failure"));

        await new DeepgramSpeakConnectionCleanup(NullLogger.Instance)
            .CleanupAsync(client.Object, source, true, false, caller.Token);

        Assert.True(source.IsCancellationRequested);
        client.Verify(x => x.Stop(source, false), Times.Once);
        client.Verify(x => x.SendClose(false, source), Times.Once);
        client.As<IDisposable>().Verify(x => x.Dispose(), Times.Once);
        client.Verify(x => x.Close(It.IsAny<bool>()), Times.Never);
    }

    [Fact]
    public async Task SynthesizeAsync_CancelledWhileWaitingForAudio_StopsWithIndependentCleanupToken()
    {
        var waitingForAudio = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        bool? cleanupWasCancelled = null;
        var client = new Mock<DeepgramSpeakWebSocketClient>();
        client.As<IDisposable>().Setup(x => x.Dispose());
        client.Setup(ConnectRequest).ReturnsAsync(true);
        client.Setup(x => x.Flush()).Callback(() => waitingForAudio.TrySetResult());
        client.Setup(x => x.Stop(It.IsAny<CancellationTokenSource>(), false))
            .Callback<CancellationTokenSource, bool>((source, _) => cleanupWasCancelled = source.IsCancellationRequested)
            .ReturnsAsync(true);
        var adapter = CreateAdapter(
            new DeepgramOptions { ApiKey = "synthetic" },
            new DelegatingDeepgramSpeakWebSocketClientFactory(() => client.Object));
        using var caller = new CancellationTokenSource();
        var synthesis = ReadSynthesisAsync(adapter, caller.Token);
        try
        {
            await waitingForAudio.Task.WaitAsync(TimeSpan.FromSeconds(2));
            Assert.False(synthesis.IsCompleted);
            caller.Cancel();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => synthesis.WaitAsync(TimeSpan.FromSeconds(2)));
            Assert.False(cleanupWasCancelled);
            client.Verify(x => x.Stop(It.IsAny<CancellationTokenSource>(), false), Times.Once);
            client.As<IDisposable>().Verify(x => x.Dispose(), Times.Once);
        }
        finally
        {
            caller.Cancel();
            try { await synthesis.WaitAsync(TimeSpan.FromSeconds(2)); }
            catch (OperationCanceledException) { }
        }
    }

    private static Mock<DeepgramSpeakWebSocketClient> CreateClientWithUnflushedAudio()
    {
        EventHandler<AudioResponse>? onAudio = null;
        var client = CreateSubscribedClient(captureAudio: handler => onAudio = handler);
        client.Setup(ConnectRequest).ReturnsAsync(true);
        client.Setup(c => c.SpeakWithText(It.IsAny<string>())).Callback(() =>
        {
            onAudio?.Invoke(null, new AudioResponse { Stream = new MemoryStream(new byte[] { 1, 2, 3 }) });
        });
        client.Setup(c => c.Flush());
        return client;
    }
}
