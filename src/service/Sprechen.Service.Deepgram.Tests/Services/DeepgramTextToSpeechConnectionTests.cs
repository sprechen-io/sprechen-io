using Moq;
using System.Net.WebSockets;
using Xunit;
using static Sprechen.Service.Deepgram.Tests.Services.DeepgramTextToSpeechTestSetup;

namespace Sprechen.Service.Deepgram.Tests.Services;

[Collection(nameof(DeepgramTextToSpeechAdapterTests))]
public sealed class DeepgramTextToSpeechConnectionTests
{
    [Fact]
    public async Task SynthesizeAsync_WhenConnectReturnsFalse_Throws()
    {
        var wsClient = CreateSubscribedClient();
        wsClient.Setup(ConnectRequest)
            .ReturnsAsync(false);
        wsClient.As<IDisposable>().Setup(c => c.Dispose());

        var factory = new DelegatingDeepgramSpeakWebSocketClientFactory(() => wsClient.Object);

        var adapter = CreateAdapter(new DeepgramOptions
        {
            ApiKey = "k",
            Endpoint = "https://api.eu.deepgram.com/",
            TtsRateLimitMaxRetries = 2,
            TtsRateLimitInitialDelayMs = 0,
            TtsRateLimitMaxDelayMs = 0
        }, factory);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            DrainSynthesisAsync(adapter.SynthesizeAsync("Hello", AudioMimeType.Pcm, "de", CancellationToken.None)));

        wsClient.As<IDisposable>().Verify(c => c.Dispose(), Times.Once);
        Assert.Equal(1, factory.CreateCalls);

        wsClient.VerifyAll();
    }

    [Fact]
    public async Task SynthesizeAsync_WhenConnectThrowsWebSocketException_Wraps()
    {
        var wsClient = CreateSubscribedClient();
        wsClient.Setup(ConnectRequest)
            .ThrowsAsync(new WebSocketException("boom"));
        wsClient.As<IDisposable>().Setup(c => c.Dispose());

        var factory = new DelegatingDeepgramSpeakWebSocketClientFactory(() => wsClient.Object);

        var adapter = CreateAdapter(new DeepgramOptions
        {
            ApiKey = "k",
            Endpoint = "https://api.eu.deepgram.com/",
            TtsEndpoint = "https://api.deepgram.com"
        }, factory);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            DrainSynthesisAsync(adapter.SynthesizeAsync("Hello", AudioMimeType.Pcm, "de", CancellationToken.None)));

        Assert.Contains("connection failed", exception.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("wss://", exception.Message, StringComparison.OrdinalIgnoreCase);

        wsClient.As<IDisposable>().Verify(c => c.Dispose(), Times.Once);
        Assert.Equal(1, factory.CreateCalls);

        wsClient.VerifyAll();
    }

    [Fact]
    public async Task SynthesizeAsync_WhenConnectReturns429WithDoubleQuotes_ThrowsRateLimited()
    {
        var wsClient = CreateSubscribedClient();
        wsClient.Setup(ConnectRequest)
            .ThrowsAsync(new WebSocketException("The server returned status code \"429\" when status code \"101\" was expected."));
        wsClient.As<IDisposable>().Setup(c => c.Dispose());

        var factory = new DelegatingDeepgramSpeakWebSocketClientFactory(() => wsClient.Object);

        var adapter = CreateAdapter(new DeepgramOptions
        {
            ApiKey = "k",
            Endpoint = "https://api.eu.deepgram.com/",
            TtsRateLimitMaxRetries = 0
        }, factory);

        await Assert.ThrowsAsync<SpeechProviderRateLimitedException>(() =>
            DrainSynthesisAsync(adapter.SynthesizeAsync("Hello", AudioMimeType.Pcm, "de", CancellationToken.None)));

        wsClient.Verify(ConnectRequest, Times.Once);

        wsClient.As<IDisposable>().Verify(c => c.Dispose(), Times.Once);
        Assert.Equal(1, factory.CreateCalls);

        wsClient.VerifyAll();
    }
}
