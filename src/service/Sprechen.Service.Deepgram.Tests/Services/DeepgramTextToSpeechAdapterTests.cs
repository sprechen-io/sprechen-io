using global::Deepgram.Models.Speak.v2.WebSocket;
using Moq;
using Xunit;
using static Sprechen.Service.Deepgram.Tests.Services.DeepgramTextToSpeechTestSetup;

namespace Sprechen.Service.Deepgram.Tests.Services;

[Collection(nameof(DeepgramTextToSpeechAdapterTests))]
public sealed class DeepgramTextToSpeechAdapterTests
{
    [Fact]
    public async Task SynthesizeAsync_Pcm_UsesWebSocketAndStreamsAudio()
    {
        EventHandler<AudioResponse>? onAudio = null;
        EventHandler<FlushedResponse>? onFlushed = null;
        SpeakSchema? capturedSchema = null;
        Dictionary<string, string>? capturedAddons = null;

        var wsClient = CreateSubscribedClient(
            captureAudio: handler => onAudio = handler,
            captureFlushed: handler => onFlushed = handler);

        wsClient.Setup(c => c.Connect(
                It.IsAny<SpeakSchema>(),
                It.IsAny<CancellationTokenSource>(),
                It.Is<Dictionary<string, string>>(addons => addons.ContainsKey("mip_opt_out") && addons["mip_opt_out"] == "true"),
                It.IsAny<Dictionary<string, string>>()))
            .Callback<SpeakSchema, CancellationTokenSource, Dictionary<string, string>, Dictionary<string, string>>((schema, _, addons, _) =>
            {
                capturedSchema = schema;
                capturedAddons = addons;
            })
            .ReturnsAsync(true);

        wsClient.Setup(c => c.SpeakWithText(It.IsAny<string>()))
            .Callback(() =>
            {
                onAudio?.Invoke(null, new AudioResponse { Stream = new MemoryStream(new byte[] { 1, 2, 3, 4 }) });
            });

        wsClient.Setup(c => c.Flush())
            .Callback(() => onFlushed?.Invoke(null, new FlushedResponse()));

        // Nach Flushed wird die Verbindung mit SendClose geschlossen und der Client freigegeben.
        wsClient.Setup(c => c.SendClose(It.IsAny<bool>(), It.IsAny<CancellationTokenSource>())).Returns(Task.CompletedTask);
        wsClient.As<IDisposable>().Setup(c => c.Dispose());

        var factory = new DelegatingDeepgramSpeakWebSocketClientFactory(() => wsClient.Object);

        var adapter = CreateAdapter(new DeepgramOptions
        {
            ApiKey = "k",
            Endpoint = "https://api.eu.deepgram.com/",
            TtsModels = new Dictionary<string, string> { ["de"] = "aura-2-aurelia-de" }
        }, factory);

        var chunks = new List<byte[]>();
        await foreach (var audioChunk in adapter.SynthesizeAsync("Hello", AudioMimeType.Pcm, "de", CancellationToken.None))
        {
            Assert.Equal(AudioMimeType.Pcm, audioChunk.Mime);
            Assert.Equal(24_000, audioChunk.SampleRateHz);
            chunks.Add(audioChunk.Data);
        }

        var chunk = Assert.Single(chunks);
        Assert.Equal(new byte[] { 1, 2, 3, 4 }, chunk);

        Assert.NotNull(capturedSchema);
        Assert.Equal("aura-2-aurelia-de", capturedSchema!.Model);
        Assert.Equal("linear16", capturedSchema.Encoding);
        Assert.Equal(24_000, capturedSchema.SampleRate);

        Assert.NotNull(capturedAddons);
        Assert.Equal("true", capturedAddons!["mip_opt_out"]);
        Assert.Equal(1, factory.CreateCalls);

        // Die Bereinigung darf hier kein zusätzliches Stop ausführen.
        wsClient.Verify(c => c.Stop(It.IsAny<CancellationTokenSource>(), It.IsAny<bool>()), Times.Never);
        wsClient.Verify(c => c.SendClose(It.IsAny<bool>(), It.IsAny<CancellationTokenSource>()), Times.Once);
        wsClient.As<IDisposable>().Verify(c => c.Dispose(), Times.Once);

        wsClient.VerifyAll();
    }

    [Fact]
    public async Task SynthesizeAsync_NonPcm_Throws()
    {
        var adapter = CreateAdapter(new DeepgramOptions { ApiKey = "k", Endpoint = "https://api.eu.deepgram.com/" });

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            DrainSynthesisAsync(adapter.SynthesizeAsync("Hello", AudioMimeType.Mp3, "de", CancellationToken.None)));
    }

    [Fact]
    public async Task SynthesizeAsync_MissingModelMapping_Throws()
    {
        var adapter = CreateAdapter(new DeepgramOptions
        {
            ApiKey = "k",
            Endpoint = "https://api.eu.deepgram.com/",
            TtsModels = new Dictionary<string, string> { ["en"] = "aura-2-thalia-en" }
        });

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            DrainSynthesisAsync(adapter.SynthesizeAsync("Hello", AudioMimeType.Pcm, "de", CancellationToken.None)));
    }

    [Fact]
    public async Task SynthesizeAsync_MissingLanguageCode_Throws()
    {
        var adapter = CreateAdapter(new DeepgramOptions
        {
            ApiKey = "k",
            Endpoint = "https://api.eu.deepgram.com/",
            TtsModels = new Dictionary<string, string> { ["de"] = "aura-2-aurelia-de" }
        });

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            DrainSynthesisAsync(adapter.SynthesizeAsync("Hello", AudioMimeType.Pcm, languageCode: null, CancellationToken.None)));
    }

    [Fact]
    public async Task SynthesizeAsync_InvalidSampleRate_Throws()
    {
        var adapter = CreateAdapter(new DeepgramOptions
        {
            ApiKey = "k",
            Endpoint = "https://api.eu.deepgram.com/",
            TtsSampleRateHz = 12_345
        });

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            DrainSynthesisAsync(adapter.SynthesizeAsync("Hello", AudioMimeType.Pcm, "de", CancellationToken.None)));
    }
}
