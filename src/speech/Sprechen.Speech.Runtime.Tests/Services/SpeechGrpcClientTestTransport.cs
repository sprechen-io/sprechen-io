using Grpc.Core;
using Moq;
using Moq.Language.Flow;
using Sprechen.Proto;
using Sprechen.Speech.Runtime.Tests.TestDoubles;
using SpeechGrpcClient = Sprechen.Proto.Speech.SpeechClient;

namespace Sprechen.Speech.Runtime.Tests.Services;

internal sealed class SpeechGrpcClientTestTransport
{
    internal Mock<SpeechGrpcClient> Client { get; } = new(MockBehavior.Strict, new NoOpCallInvoker());

    internal ISetup<SpeechGrpcClient, AsyncDuplexStreamingCall<AudioChunk, SpeechConversationEventMessage>>
        SetUpConversationStream()
    {
        return Client.Setup(client => client.SpeechToConversationStream(
            It.IsAny<Metadata>(),
            It.IsAny<DateTime?>(),
            It.IsAny<CancellationToken>()));
    }
}
