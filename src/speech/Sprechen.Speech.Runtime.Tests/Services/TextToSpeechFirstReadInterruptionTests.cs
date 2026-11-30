using Grpc.Core;
using Sprechen.Speech.Runtime.Tests.TestDoubles;
using static Sprechen.Speech.Runtime.Tests.Services.TextToSpeechFaultPhaseTestSetup;

namespace Sprechen.Speech.Runtime.Tests.Services;

[Collection(CollectionName)]
public sealed class TextToSpeechFirstReadInterruptionTests
{
    [Fact]
    public async Task SpeakAsync_WhenCallerCancelsDuringMeasuredFirstRead_DoesNotRetry()
    {
        var streamCalls = 0;
        var cts = new CancellationTokenSource();
        var setup = CreateFaultPhaseSetup();
        setup.SetUpStreamCall()
            .Returns(() =>
            {
                streamCalls++;
                return CreateCall(
                    new ActionThenFaultStreamReader(
                        cts.Cancel,
                        new RpcException(new Status(StatusCode.Internal, ObservedTransportFaultDetail))));
            });
        var sut = setup.CreatePlayer(new BargeInCoordinator());

        await Assert.ThrowsAnyAsync<Exception>(
            () => sut.SpeakAsync("Hallo", "de", cts.Token));

        Assert.Equal(1, streamCalls);
    }

    [Fact]
    public async Task SpeakAsync_WhenBargeInCancelsSnapshotDuringMeasuredFirstRead_DoesNotRetry()
    {
        var streamCalls = 0;
        var bargeIn = new BargeInCoordinator();
        var setup = CreateFaultPhaseSetup();
        setup.SetUpStreamCall()
            .Returns(() =>
            {
                streamCalls++;
                return CreateCall(
                    new ActionThenFaultStreamReader(
                        bargeIn.BargeIn,
                        new RpcException(new Status(StatusCode.Internal, ObservedTransportFaultDetail))));
            });
        var sut = setup.CreatePlayer(bargeIn);

        await Assert.ThrowsAnyAsync<Exception>(
            () => sut.SpeakAsync("Hallo", "de", CancellationToken.None));

        Assert.Equal(1, streamCalls);
    }

    [Fact]
    public async Task SpeakAsync_WhenPlaybackSupersessionCancelsDuringMeasuredFirstRead_DoesNotRetry()
    {
        var streamCalls = 0;
        var playbackCancellation = new TextToSpeechPlaybackCancellationState();
        var setup = CreateFaultPhaseSetup();
        setup.SetUpStreamCall()
            .Returns(() =>
            {
                streamCalls++;
                return CreateCall(
                    new ActionThenFaultStreamReader(
                        () => playbackCancellation.Replace(),
                        new RpcException(new Status(StatusCode.Internal, ObservedTransportFaultDetail))));
            });
        var sut = setup.CreatePlayer(new BargeInCoordinator(), playbackCancellation: playbackCancellation);

        await Assert.ThrowsAnyAsync<Exception>(
            () => sut.SpeakAsync("Hallo", "de", CancellationToken.None));

        Assert.Equal(1, streamCalls);
    }
}
