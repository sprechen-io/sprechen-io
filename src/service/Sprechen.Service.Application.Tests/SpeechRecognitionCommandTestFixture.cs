using Moq;

namespace Sprechen.Service.Application.Tests;

internal sealed class SpeechRecognitionCommandTestFixture
{
    public Mock<IConversationalSpeechToTextService> ConversationProvider { get; } = new(MockBehavior.Strict);

    public void SetUpConversation(string? languageCode, params SpeechConversationEvent[] events)
    {
        ConversationProvider
            .Setup(service => service.StreamConversationAsync(
                It.IsAny<IAsyncEnumerable<byte[]>>(),
                AudioMimeType.Pcm,
                It.IsAny<CancellationToken>(),
                languageCode,
                RecognitionProfile.Conversational))
            .Returns(StreamEvents(events));
    }

    public static async IAsyncEnumerable<byte[]> EmptyChunks()
    {
        await Task.Yield();
        yield break;
    }

    private static async IAsyncEnumerable<SpeechConversationEvent> StreamEvents(SpeechConversationEvent[] events)
    {
        foreach (var conversationEvent in events)
        {
            await Task.Yield();
            yield return conversationEvent;
        }
    }
}
