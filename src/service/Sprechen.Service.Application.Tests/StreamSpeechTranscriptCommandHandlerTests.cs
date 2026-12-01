using Xunit;
using Sprechen.Service.Application.Cqrs.SpeechTranscription;
using static Sprechen.Service.Application.Tests.SpeechRecognitionCommandTestFixture;

namespace Sprechen.Service.Application.Tests;

public sealed class StreamSpeechTranscriptCommandHandlerTests
{
    [Fact]
    public async Task HandleAsync_StreamsConversationEventsFromProvider()
    {
        var fixture = new SpeechRecognitionCommandTestFixture();
        fixture.SetUpConversation(
            "de",
            new SpeechConversationTranscriptFinalizedEvent("hallo", 80, null),
            new SpeechConversationCompletedEvent());
        var handler = new StreamSpeechTranscriptCommandHandler(fixture.ConversationProvider.Object);

        var collected = new List<SpeechConversationEvent>();
        var stream = await handler.HandleAsync(new StreamSpeechTranscriptCommand(EmptyChunks(), AudioMimeType.Pcm, "de"), CancellationToken.None);
        await foreach (var conversationEvent in stream)
        {
            collected.Add(conversationEvent);
        }

        Assert.Equal(2, collected.Count);
        Assert.IsType<SpeechConversationTranscriptFinalizedEvent>(collected[0]);
        Assert.IsType<SpeechConversationCompletedEvent>(collected[1]);
        fixture.ConversationProvider.VerifyAll();
    }

    [Fact]
    public async Task HandleAsync_WhenLanguageCodeIsBlankThrows()
    {
        var fixture = new SpeechRecognitionCommandTestFixture();
        var handler = new StreamSpeechTranscriptCommandHandler(fixture.ConversationProvider.Object);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            handler.HandleAsync(new StreamSpeechTranscriptCommand(EmptyChunks(), AudioMimeType.Pcm, "  "), CancellationToken.None));
    }

    [Fact]
    public void Constructor_WhenConversationalServiceIsNullThrows()
    {
        Assert.Throws<ArgumentNullException>(() => new StreamSpeechTranscriptCommandHandler(null!));
    }
}
