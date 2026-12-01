using Xunit;
using Sprechen.Service.Application.Cqrs.SpeechConversation;
using static Sprechen.Service.Application.Tests.SpeechRecognitionCommandTestFixture;

namespace Sprechen.Service.Application.Tests;

public sealed class StreamSpeechConversationCommandHandlerTests
{
    [Fact]
    public async Task HandleAsync_StreamsAllConversationEvents()
    {
        var fixture = new SpeechRecognitionCommandTestFixture();
        fixture.SetUpConversation(null, new SpeechConversationCompletedEvent());
        var handler = new StreamSpeechConversationCommandHandler(fixture.ConversationProvider.Object);

        var collected = new List<SpeechConversationEvent>();
        var stream = await handler.HandleAsync(new StreamSpeechConversationCommand(EmptyChunks(), AudioMimeType.Pcm, LanguageCode: null), CancellationToken.None);
        await foreach (var conversationEvent in stream)
        {
            collected.Add(conversationEvent);
        }

        Assert.Single(collected);
        Assert.IsType<SpeechConversationCompletedEvent>(collected[0]);
        fixture.ConversationProvider.VerifyAll();
    }

    [Fact]
    public void Constructor_WhenConversationalServiceIsNullThrows()
    {
        Assert.Throws<ArgumentNullException>(() => new StreamSpeechConversationCommandHandler(null!));
    }
}
