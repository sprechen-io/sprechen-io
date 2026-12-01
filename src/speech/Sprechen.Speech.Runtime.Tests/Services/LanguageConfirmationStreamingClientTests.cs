using Bunit;
using Moq;
using Sprechen.Speech.Runtime.Tests.TestDoubles;
using AppSupportedLanguage = Sprechen.Speech.LanguageContracts.SupportedLanguage;
using AppSupportedLanguages = Sprechen.Speech.LanguageContracts.SupportedLanguages;
using static Sprechen.Speech.Runtime.Tests.Services.SpeechStreamingTestFixture;

namespace Sprechen.Speech.Runtime.Tests.Services;

public sealed class LanguageConfirmationStreamingClientTests : TestContext
{
    [Fact]
    public async Task StartAsync_WhenInvoked_CreatesLocalChunkSourceAndReturnsSession()
    {
        await using var chunkSource = CreatePcmChunkSource();
        var chunkSourceFactory = new FixedSpeechCaptureLocalSessionChunkSourceFactory(chunkSource);

        var bargeIn = CreateBargeInHandler();
        var speechCall = CreateFinalTranscriptCall();
        var supportedLanguagesClient = CreateGermanSupportedLanguagesClient();

        var transport = new SpeechGrpcClientTestTransport();
        transport.SetUpConversationStream()
            .Returns(speechCall);

        var client = new LanguageConfirmationStreamingClient(
            chunkSourceFactory,
            bargeIn.Object,
            supportedLanguagesClient.Object,
            transport.Client.Object);

        var session = await client.StartAsync(languageCode: "de", cancellationToken: CancellationToken.None);

        Assert.IsType<LanguageConfirmationStreamingSession>(session);

        bargeIn.Verify(h => h.OnSpeechCaptureStartingAsync(It.IsAny<CancellationToken>()), Times.Once);
        supportedLanguagesClient.Verify(client => client.GetAsync(It.IsAny<CancellationToken>()), Times.Once);
        Assert.Equal(1, chunkSourceFactory.CreateCallCount);
        transport.Client.VerifyAll();

        chunkSource.PushChunk(new byte[] { 1, 2 });
        chunkSource.Complete();
        await session.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task StartAsync_WhenRemoteOpenFails_DisposesChunkSource()
    {
        await using var chunkSource = CreatePcmChunkSource();
        var chunkSourceFactory = new FixedSpeechCaptureLocalSessionChunkSourceFactory(chunkSource);

        var bargeIn = CreateBargeInHandler();
        var supportedLanguagesClient = CreateGermanSupportedLanguagesClient();

        var transport = new SpeechGrpcClientTestTransport();
        transport.SetUpConversationStream()
            .Throws(new InvalidOperationException("boom"));

        var client = new LanguageConfirmationStreamingClient(
            chunkSourceFactory,
            bargeIn.Object,
            supportedLanguagesClient.Object,
            transport.Client.Object);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => client.StartAsync(languageCode: "de", cancellationToken: CancellationToken.None));
        Assert.Contains("boom", exception.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(1, chunkSource.DisposeCallCount);
    }

    private static Mock<ISupportedLanguagesClient> CreateGermanSupportedLanguagesClient()
    {
        var supportedLanguagesClient = new Mock<ISupportedLanguagesClient>(MockBehavior.Strict);
        supportedLanguagesClient
            .Setup(client => client.GetAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AppSupportedLanguages("de", new[]
            {
                new AppSupportedLanguage("de", "Deutsch")
            }));
        return supportedLanguagesClient;
    }
}
