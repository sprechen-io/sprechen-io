using global::Deepgram.Models.Speak.v2.WebSocket;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Sprechen.Service.Deepgram.Services;
using System.Linq.Expressions;
using DeepgramSpeakWebSocketClient = global::Deepgram.Clients.Interfaces.v2.ISpeakWebSocketClient;

namespace Sprechen.Service.Deepgram.Tests.Services;

internal static class DeepgramTextToSpeechTestSetup
{
    internal static readonly Expression<Func<DeepgramSpeakWebSocketClient, Task<bool>>> ConnectRequest =
        client => client.Connect(
            It.IsAny<SpeakSchema>(),
            It.IsAny<CancellationTokenSource>(),
            It.IsAny<Dictionary<string, string>>(),
            It.IsAny<Dictionary<string, string>>());

    public static DeepgramTextToSpeechAdapter CreateAdapter(
        DeepgramOptions settings,
        IDeepgramSpeakWebSocketClientFactory? factory = null)
    {
        factory ??= new DelegatingDeepgramSpeakWebSocketClientFactory(static () =>
            throw new InvalidOperationException("WebSocket client factory should not be used in this scenario."));
        var options = Microsoft.Extensions.Options.Options.Create(settings);
        return new DeepgramTextToSpeechAdapter(
            factory,
            new DeepgramTtsModelMap(options),
            options,
            NullLogger<DeepgramTextToSpeechAdapter>.Instance);
    }

    public static Mock<DeepgramSpeakWebSocketClient> CreateSubscribedClient(
        Action<EventHandler<AudioResponse>>? captureAudio = null,
        Action<EventHandler<FlushedResponse>>? captureFlushed = null)
    {
        var client = new Mock<DeepgramSpeakWebSocketClient>(MockBehavior.Strict);
        client.Setup(c => c.Subscribe(It.IsAny<EventHandler<AudioResponse>>()))
            .Callback<EventHandler<AudioResponse>>(handler => captureAudio?.Invoke(handler))
            .ReturnsAsync(true);
        client.Setup(c => c.Subscribe(It.IsAny<EventHandler<FlushedResponse>>()))
            .Callback<EventHandler<FlushedResponse>>(handler => captureFlushed?.Invoke(handler))
            .ReturnsAsync(true);
        client.Setup(c => c.Subscribe(It.IsAny<EventHandler<WarningResponse>>())).ReturnsAsync(true);
        client.Setup(c => c.Subscribe(It.IsAny<EventHandler<ErrorResponse>>())).ReturnsAsync(true);
        return client;
    }

    public static (DeepgramTextToSpeechAdapter Adapter, DelegatingDeepgramSpeakWebSocketClientFactory Factory)
        CreateAdapterWithDisposableClient(Mock<DeepgramSpeakWebSocketClient> client, DeepgramOptions? settings = null)
    {
        client.As<IDisposable>().Setup(c => c.Dispose());
        var factory = new DelegatingDeepgramSpeakWebSocketClientFactory(() => client.Object);
        var adapter = CreateAdapter(
            settings ?? new DeepgramOptions { ApiKey = "k", Endpoint = "https://api.eu.deepgram.com/" },
            factory);
        return (adapter, factory);
    }

    public static async Task<List<AudioSynthesisChunk>> ReadSynthesisAsync(
        DeepgramTextToSpeechAdapter adapter,
        CancellationToken token)
    {
        var chunks = new List<AudioSynthesisChunk>();
        await foreach (var chunk in adapter.SynthesizeAsync("Synthetic prompt", AudioMimeType.Pcm, "de", token))
        {
            chunks.Add(chunk);
        }

        return chunks;
    }

    public static async Task DrainSynthesisAsync(IAsyncEnumerable<AudioSynthesisChunk> synthesis)
    {
        await foreach (var _ in synthesis)
        {
        }
    }
}
