using Grpc.Core;
using Sprechen.Proto;
using static Sprechen.Speech.Runtime.Tests.Services.TextToSpeechFaultPhaseTestSetup;
using Sprechen.Tests.TestDoubles;

namespace Sprechen.Speech.Runtime.Tests.Services;

[Collection(CollectionName)]
public sealed class TextToSpeechBeforePlaybackFaultTests
{
    [Fact]
    public async Task SpeakAsync_WhenCallCreationThrowsMeasuredInternal_DoesNotRetry()
    {
        var streamCalls = 0;
        var setup = CreateFaultPhaseSetup();
        setup.SetUpStreamCall()
            .Returns(() =>
            {
                streamCalls++;
                throw new RpcException(new Status(StatusCode.Internal, ObservedTransportFaultDetail));
            });
        var sut = setup.CreatePlayer(new BargeInCoordinator());

        await Assert.ThrowsAsync<SpeechErrorException>(
            () => sut.SpeakAsync("Hallo", "de", CancellationToken.None));

        Assert.Equal(1, streamCalls);
    }

    [Fact]
    public async Task SpeakAsync_WhenEmptyStreamSucceeds_DoesNotRetry()
    {
        var streamCalls = 0;
        var setup = CreateFaultPhaseSetup();
        setup.SetUpStreamCall()
            .Returns(() =>
            {
                streamCalls++;
                return CreateCall(SequenceAsyncStreamReader<AudioResponse>.RespectingCancellation(Array.Empty<AudioResponse>()));
            });
        var sut = setup.CreatePlayer(new BargeInCoordinator());

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => sut.SpeakAsync("Hallo", "de", CancellationToken.None));

        Assert.Equal(1, streamCalls);
    }

    [Fact]
    public async Task SpeakAsync_WhenFailedToFetchWithoutReadingNextMessage_DoesNotRetry()
    {
        var streamCalls = 0;
        var setup = CreateFaultPhaseSetup();
        setup.SetUpStreamCall()
            .Returns(() =>
            {
                streamCalls++;
                return CreateCall(
                    SequenceAsyncStreamReader<AudioResponse>.RespectingCancellation(
                        Array.Empty<AudioResponse>(),
                        new RpcException(
                            new Status(StatusCode.Internal, "HttpRequestException: TypeError: Failed to fetch"))));
            });
        var sut = setup.CreatePlayer(new BargeInCoordinator());

        await Assert.ThrowsAsync<SpeechErrorException>(
            () => sut.SpeakAsync("Hallo", "de", CancellationToken.None));

        Assert.Equal(1, streamCalls);
    }
}
