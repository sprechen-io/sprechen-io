using Moq;
using Sprechen.Service.Core.Services;
using Xunit;

namespace Sprechen.Service.Core.Tests;

public sealed class RecognitionProfileOrchestratorThreadingTests
{
    [Theory]
    [InlineData(RecognitionProfile.Spelling)]
    [InlineData(RecognitionProfile.Digits)]
    [InlineData(RecognitionProfile.Conversational)]
    public async Task TranscribeStreamingAsync_ForwardsOptionsAndEffectiveLanguageToProvider(RecognitionProfile profile)
    {
        var chunks = EmptyChunks();
        using var cancellation = new CancellationTokenSource();
        var keyterms = new SpeechKeyterms(["Berlin"], KeytermComposition.WithoutServerBase);
        var request = new SpeechTranscriptionRequest(AudioMimeType.Pcm)
        {
            LanguageCode = " DE-de ",
            RecognitionProfile = profile,
            Keyterms = keyterms,
            ClientCorrelationId = "request-id",
            IsDiagnostic = true
        };
        var expectedRequest = request with { LanguageCode = "de" };
        var sttProvider = new Mock<ISpeechToTextProvider>(MockBehavior.Strict);
        sttProvider
            .Setup(provider => provider.TranscribeStreamingAsync(chunks, expectedRequest, cancellation.Token))
            .ReturnsAsync(new SpeechTranscript("hallo", 80));
        var service = CreateService(sttProvider: sttProvider.Object);

        await service.TranscribeStreamingAsync(chunks, request, cancellation.Token);

        sttProvider.VerifyAll();
    }

    [Fact]
    public async Task TranscribeStreamingAsync_WhenProfileOmitted_DefaultsToConversational()
    {
        var captured = (RecognitionProfile?)null;
        var sttProvider = new Mock<ISpeechToTextProvider>(MockBehavior.Strict);
        sttProvider
            .Setup(provider => provider.TranscribeStreamingAsync(
                It.IsAny<IAsyncEnumerable<byte[]>>(),
                It.Is<SpeechTranscriptionRequest>(request => request.Mime == AudioMimeType.Pcm && request.LanguageCode == "de"),
                It.IsAny<CancellationToken>()))
            .Callback((IAsyncEnumerable<byte[]> _, SpeechTranscriptionRequest request, CancellationToken _) =>
                captured = request.RecognitionProfile)
            .ReturnsAsync(new SpeechTranscript("hallo", 80));
        var service = CreateService(sttProvider: sttProvider.Object);

        await service.TranscribeStreamingAsync(EmptyChunks(), new(AudioMimeType.Pcm) { LanguageCode = "de" }, CancellationToken.None);

        Assert.Equal(RecognitionProfile.Conversational, captured);
    }

    [Fact]
    public async Task TranscribeStreamingAsync_WhenLanguageOmitted_RejectsBeforeProviderDispatch()
    {
        var provider = new Mock<ISpeechToTextProvider>(MockBehavior.Strict);
        var service = CreateService(sttProvider: provider.Object);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.TranscribeStreamingAsync(EmptyChunks(), new(AudioMimeType.Pcm), CancellationToken.None));

        Assert.Contains("LanguageCode is required.", exception.Message);
        provider.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(RecognitionProfile.Spelling)]
    [InlineData(RecognitionProfile.Digits)]
    [InlineData(RecognitionProfile.Conversational)]
    public async Task StreamConversationAsync_ForwardsRecognitionProfileToProviderPort(RecognitionProfile profile)
    {
        var captured = (RecognitionProfile?)null;
        var conversationalProvider = new Mock<IConversationalSpeechToTextProvider>(MockBehavior.Strict);
        conversationalProvider
            .Setup(provider => provider.StreamConversationAsync(
                It.IsAny<IAsyncEnumerable<byte[]>>(),
                AudioMimeType.Pcm,
                It.IsAny<CancellationToken>(),
                "de",
                It.IsAny<RecognitionProfile>()))
            .Callback((IAsyncEnumerable<byte[]> _, AudioMimeType _, CancellationToken _, string? _, RecognitionProfile p) => captured = p)
            .Returns(EmptyConversationStream());
        var service = CreateService(conversationalProvider: conversationalProvider.Object);

        await foreach (var _ in service.StreamConversationAsync(EmptyChunks(), AudioMimeType.Pcm, CancellationToken.None, "de", profile))
        {
        }

        Assert.Equal(profile, captured);
        conversationalProvider.VerifyAll();
    }

    private static SpeechService CreateService(
        ISpeechToTextProvider? sttProvider = null,
        IConversationalSpeechToTextProvider? conversationalProvider = null)
    {
        var supportedLanguages = new TestSupportedLanguagesService();
        return new SpeechService(
            new SpeechTranscriptionOrchestrator(
                sttProvider ?? Mock.Of<ISpeechToTextProvider>(MockBehavior.Strict),
                supportedLanguages),
            new SpeechSynthesisOrchestrator(
                Mock.Of<ITextToSpeechProvider>(MockBehavior.Strict),
                supportedLanguages),
            new SpeechConversationStreamOrchestrator(
                conversationalProvider ?? new ThrowingConversationalSpeechToTextProvider(),
                supportedLanguages));
    }

    private static async IAsyncEnumerable<byte[]> EmptyChunks()
    {
        await Task.Yield();
        yield break;
    }

    private static async IAsyncEnumerable<SpeechConversationEvent> EmptyConversationStream()
    {
        await Task.Yield();
        yield break;
    }
}
