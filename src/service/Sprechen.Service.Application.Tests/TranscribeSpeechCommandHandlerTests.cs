using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;
using Sprechen.Service.Application.Cqrs.SpeechTranscription;
using static Sprechen.Service.Application.Tests.SpeechRecognitionCommandTestFixture;

namespace Sprechen.Service.Application.Tests;

public sealed class TranscribeSpeechCommandHandlerTests
{
    [Fact]
    public async Task HandleAsync_WhenProviderReturnsTranscriptReturnsTypedResult()
    {
        var speechToText = ProviderReturning(new SpeechTranscript("hallo welt", 92));
        var handler = CreateHandler(speechToText.Object);

        var result = await handler.HandleAsync(new TranscribeSpeechCommand(EmptyChunks(), AudioMimeType.Pcm, "de"), CancellationToken.None);

        Assert.False(result.IsEmpty);
        Assert.Equal("hallo welt", result.Transcript.Text);
        Assert.Equal(92, result.Transcript.ConfidencePercent);
        speechToText.VerifyAll();
    }

    [Fact]
    public async Task HandleAsync_WhenProviderReturnsEmptyTranscriptFlagsResultAsEmpty()
    {
        var speechToText = ProviderReturning(new SpeechTranscript(string.Empty, null));
        var handler = CreateHandler(speechToText.Object);

        var result = await handler.HandleAsync(new TranscribeSpeechCommand(EmptyChunks(), AudioMimeType.Pcm, "de"), CancellationToken.None);

        Assert.True(result.IsEmpty);
        Assert.Equal(string.Empty, result.Transcript.Text);
        speechToText.VerifyAll();
    }

    [Fact]
    public async Task HandleAsync_WhenLanguageCodeIsBlankThrows()
    {
        var speechToText = new Mock<ISpeechToTextService>(MockBehavior.Strict);
        var handler = CreateHandler(speechToText.Object);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            handler.HandleAsync(new TranscribeSpeechCommand(EmptyChunks(), AudioMimeType.Pcm, "  "), CancellationToken.None));
    }

    [Fact]
    public void Constructor_WhenSpeechToTextIsNullThrows()
    {
        Assert.Throws<ArgumentNullException>(() => new TranscribeSpeechCommandHandler(null!, NullLogger<TranscribeSpeechCommandHandler>.Instance));
    }

    [Fact]
    public async Task HandleAsync_WhenCommandCarriesClientCorrelationId_ForwardsItToTheProvider()
    {
        // Die Korrelationskennung muss vom Kommando unverändert an den Transkriptionsdienst weitergegeben werden.
        const string correlationId = "turn-9f8e7d6c";
        var speechToText = ProviderReturning(new SpeechTranscript("hallo welt", 92), correlationId);
        var handler = CreateHandler(speechToText.Object);

        var result = await handler.HandleAsync(
            new TranscribeSpeechCommand(EmptyChunks(), AudioMimeType.Pcm, "de", ClientCorrelationId: correlationId),
            CancellationToken.None);

        Assert.False(result.IsEmpty);
        speechToText.VerifyAll();
    }

    private static Mock<ISpeechToTextService> ProviderReturning(SpeechTranscript transcript, string? correlationId = null)
    {
        var speechToText = new Mock<ISpeechToTextService>(MockBehavior.Strict);
        speechToText
            .Setup(service => service.TranscribeStreamingAsync(
                It.IsAny<IAsyncEnumerable<byte[]>>(),
                It.Is<SpeechTranscriptionRequest>(request =>
                    request.Mime == AudioMimeType.Pcm
                    && request.LanguageCode == "de"
                    && request.RecognitionProfile == RecognitionProfile.Conversational
                    && request.Keyterms == null
                    && request.ClientCorrelationId == correlationId
                    && !request.IsDiagnostic),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(transcript);
        return speechToText;
    }

    private static TranscribeSpeechCommandHandler CreateHandler(ISpeechToTextService speechToText) =>
        new(speechToText, NullLogger<TranscribeSpeechCommandHandler>.Instance);
}
