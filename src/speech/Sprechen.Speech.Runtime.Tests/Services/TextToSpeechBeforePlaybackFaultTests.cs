using Grpc.Core;
using static Sprechen.Speech.Runtime.Tests.Services.TextToSpeechFaultPhaseTestSetup;

namespace Sprechen.Speech.Runtime.Tests.Services;

[Collection(CollectionName)]
public sealed class TextToSpeechBeforePlaybackFaultTests
{
    [Fact]
    public async Task SpeakAsync_WhenCallCreationThrowsMeasuredInternal_DoesNotRetry()
    {
        var setup = CreateFaultPhaseSetup();
        setup.SetUpCountedStreamCall(_ => throw CreateObservedTransportFault());
        var sut = setup.CreatePlayer();

        await Assert.ThrowsAsync<SpeechErrorException>(
            () => SpeakAsync(sut));

        Assert.Equal(1, setup.StreamCalls);
    }

    [Fact]
    public async Task SpeakAsync_WhenEmptyStreamSucceeds_DoesNotRetry()
    {
        var setup = CreateFaultPhaseSetup();
        setup.SetUpCountedStreamCall(_ => CreateReadCall([]));
        var sut = setup.CreatePlayer();

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => SpeakAsync(sut));

        Assert.Equal(1, setup.StreamCalls);
    }

    [Fact]
    public async Task SpeakAsync_WhenFailedToFetchWithoutReadingNextMessage_DoesNotRetry()
    {
        var setup = CreateFaultPhaseSetup();
        setup.SetUpCountedStreamCall(_ => CreateReadCall(
            [],
            new RpcException(new Status(StatusCode.Internal, "HttpRequestException: TypeError: Failed to fetch"))));
        var sut = setup.CreatePlayer();

        await Assert.ThrowsAsync<SpeechErrorException>(
            () => SpeakAsync(sut));

        Assert.Equal(1, setup.StreamCalls);
    }
}
