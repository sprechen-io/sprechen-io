using Moq;
using static Sprechen.Speech.Runtime.Tests.Services.TextToSpeechFaultPhaseTestSetup;
using static Sprechen.Speech.Runtime.Tests.Services.TextToSpeechPlaybackTestFixture;

namespace Sprechen.Speech.Runtime.Tests.Services;

[Collection(CollectionName)]
public sealed class TextToSpeechAfterPlaybackStartedFaultTests
{
    [Fact]
    public async Task SpeakAsync_WhenLaterStreamReadFailsAfterOneEnqueue_DoesNotOpenASecondCall()
    {
        var enqueueCalls = 0;
        var setup = CreateFaultPhaseSetup(enqueueCalls: () => enqueueCalls++);
        setup.SetUpCountedStreamCall(_ =>
            CreateReadCall([CreateAlignedPcmChunk()], CreateObservedTransportFault()));
        var sut = setup.CreatePlayer();

        await Assert.ThrowsAsync<SpeechErrorException>(
            () => SpeakAsync(sut));

        Assert.Equal(1, setup.StreamCalls);
        Assert.Equal(1, enqueueCalls);
    }

    [Fact]
    public async Task SpeakAsync_WhenEnqueueThrowsAfterMarkStarted_DoesNotRetry()
    {
        var setup = CreateFaultPhaseSetup();
        setup.PcmPlayer
            .Setup(player => player.EnqueuePcm16LeAsync(It.IsAny<byte[]>(), It.IsAny<CancellationToken>()))
            .Throws(new InvalidOperationException("enqueue failed"));
        setup.SetUpCountedStreamCall(_ => CreateReadCall([CreateAlignedPcmChunk()]));
        var sut = setup.CreatePlayer();

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => SpeakAsync(sut));

        Assert.Equal(1, setup.StreamCalls);
    }

    [Fact]
    public async Task SpeakAsync_WhenDrainThrowsAfterEnqueue_DoesNotRetry()
    {
        var setup = CreateFaultPhaseSetup();
        setup.PcmPlayer
            .Setup(player => player.DrainAsync(It.IsAny<CancellationToken>()))
            .Throws(new InvalidOperationException("drain failed"));
        setup.SetUpCountedStreamCall(_ => CreateReadCall([CreateAlignedPcmChunk()]));
        var sut = setup.CreatePlayer();

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => SpeakAsync(sut));

        Assert.Equal(1, setup.StreamCalls);
    }
}
