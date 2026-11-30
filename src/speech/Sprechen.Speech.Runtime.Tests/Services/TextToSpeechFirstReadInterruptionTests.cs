using Sprechen.Speech.Runtime.Tests.TestDoubles;
using static Sprechen.Speech.Runtime.Tests.Services.TextToSpeechFaultPhaseTestSetup;
using static Sprechen.Speech.Runtime.Tests.Services.TextToSpeechPlaybackTestFixture;

namespace Sprechen.Speech.Runtime.Tests.Services;

[Collection(CollectionName)]
public sealed class TextToSpeechFirstReadInterruptionTests
{
    [Fact]
    public async Task SpeakAsync_WhenCallerCancelsDuringMeasuredFirstRead_DoesNotRetry()
    {
        var cts = new CancellationTokenSource();
        var setup = CreateFaultPhaseSetup();
        setup.SetUpCountedStreamCall(_ =>
            CreateStreamingCall(new ActionThenFaultStreamReader(cts.Cancel, CreateObservedTransportFault())));
        var sut = setup.CreatePlayer();

        await Assert.ThrowsAnyAsync<Exception>(
            () => SpeakAsync(sut, cts.Token));

        Assert.Equal(1, setup.StreamCalls);
    }

    [Fact]
    public async Task SpeakAsync_WhenBargeInCancelsSnapshotDuringMeasuredFirstRead_DoesNotRetry()
    {
        var bargeIn = new BargeInCoordinator();
        var setup = CreateFaultPhaseSetup();
        setup.SetUpCountedStreamCall(_ =>
            CreateStreamingCall(new ActionThenFaultStreamReader(bargeIn.BargeIn, CreateObservedTransportFault())));
        var sut = setup.CreatePlayer(bargeIn);

        await Assert.ThrowsAnyAsync<Exception>(
            () => SpeakAsync(sut));

        Assert.Equal(1, setup.StreamCalls);
    }

    [Fact]
    public async Task SpeakAsync_WhenPlaybackSupersessionCancelsDuringMeasuredFirstRead_DoesNotRetry()
    {
        var playbackCancellation = new TextToSpeechPlaybackCancellationState();
        var setup = CreateFaultPhaseSetup();
        setup.SetUpCountedStreamCall(_ =>
            CreateStreamingCall(new ActionThenFaultStreamReader(() => playbackCancellation.Replace(), CreateObservedTransportFault())));
        var sut = setup.CreatePlayer(new BargeInCoordinator(), playbackCancellation: playbackCancellation);

        await Assert.ThrowsAnyAsync<Exception>(
            () => SpeakAsync(sut));

        Assert.Equal(1, setup.StreamCalls);
    }
}
