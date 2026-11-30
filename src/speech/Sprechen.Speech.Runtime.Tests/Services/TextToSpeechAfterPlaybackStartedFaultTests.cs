using Grpc.Core;
using Moq;
using Sprechen.Proto;
using static Sprechen.Speech.Runtime.Tests.Services.TextToSpeechFaultPhaseTestSetup;
using Sprechen.Tests.TestDoubles;

namespace Sprechen.Speech.Runtime.Tests.Services;

[Collection(CollectionName)]
public sealed class TextToSpeechAfterPlaybackStartedFaultTests
{
    [Fact]
    public async Task SpeakAsync_WhenLaterStreamReadFailsAfterOneEnqueue_DoesNotOpenASecondCall()
    {
        var enqueueCalls = 0;
        var streamCalls = 0;
        var setup = CreateFaultPhaseSetup(enqueueCalls: () => enqueueCalls++);
        setup.SetUpStreamCall()
            .Returns(() =>
            {
                streamCalls++;
                return CreateCall(
                    SequenceAsyncStreamReader<AudioResponse>.RespectingCancellation(
                        [CreateChunk()],
                        new RpcException(new Status(StatusCode.Internal, ObservedTransportFaultDetail))));
            });
        var sut = setup.CreatePlayer(new BargeInCoordinator());

        await Assert.ThrowsAsync<SpeechErrorException>(
            () => sut.SpeakAsync("Hallo", "de", CancellationToken.None));

        Assert.Equal(1, streamCalls);
        Assert.Equal(1, enqueueCalls);
    }

    [Fact]
    public async Task SpeakAsync_WhenEnqueueThrowsAfterMarkStarted_DoesNotRetry()
    {
        var streamCalls = 0;
        var setup = CreateFaultPhaseSetup();
        setup.PcmPlayer
            .Setup(player => player.EnqueuePcm16LeAsync(It.IsAny<byte[]>(), It.IsAny<CancellationToken>()))
            .Throws(new InvalidOperationException("enqueue failed"));
        setup.SetUpStreamCall()
            .Returns(() =>
            {
                streamCalls++;
                return CreateCall(SequenceAsyncStreamReader<AudioResponse>.RespectingCancellation([CreateChunk()]));
            });
        var sut = setup.CreatePlayer(new BargeInCoordinator());

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => sut.SpeakAsync("Hallo", "de", CancellationToken.None));

        Assert.Equal(1, streamCalls);
    }

    [Fact]
    public async Task SpeakAsync_WhenDrainThrowsAfterEnqueue_DoesNotRetry()
    {
        var streamCalls = 0;
        var setup = CreateFaultPhaseSetup();
        setup.PcmPlayer
            .Setup(player => player.DrainAsync(It.IsAny<CancellationToken>()))
            .Throws(new InvalidOperationException("drain failed"));
        setup.SetUpStreamCall()
            .Returns(() =>
            {
                streamCalls++;
                return CreateCall(SequenceAsyncStreamReader<AudioResponse>.RespectingCancellation([CreateChunk()]));
            });
        var sut = setup.CreatePlayer(new BargeInCoordinator());

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => sut.SpeakAsync("Hallo", "de", CancellationToken.None));

        Assert.Equal(1, streamCalls);
    }
}
