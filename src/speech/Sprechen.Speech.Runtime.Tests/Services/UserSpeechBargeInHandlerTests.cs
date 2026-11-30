using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Sprechen.Speech.Runtime.Tests.TestDoubles;

namespace Sprechen.Speech.Runtime.Tests.Services;

public sealed class UserSpeechBargeInHandlerTests
{
    private readonly Mock<IBargeInCoordinator> _coordinator = new();
    private readonly Mock<IPcmAudioPlayer> _pcmPlayer = new();
    private readonly Mock<IClientMessageBus> _messageBus = new();

    [Fact]
    public async Task OnSpeechCaptureStartingAsync_WhenInvoked_BargesInAndResetsAudio()
    {
        _pcmPlayer
            .Setup(p => p.ResetAsync(It.IsAny<CancellationToken>()))
            .Returns(ValueTask.CompletedTask);

        SpeechBargeInTriggered? published = null;
        _messageBus.Setup(b => b.PublishAsync(It.IsAny<SpeechBargeInTriggered>()))
            .Callback<SpeechBargeInTriggered>(msg => published = msg)
            .Returns(ValueTask.CompletedTask);

        var handler = CreateHandler();

        await handler.OnSpeechCaptureStartingAsync(CancellationToken.None);

        _coordinator.Verify(c => c.BargeIn(), Times.Once);
        Assert.NotNull(published);
        _pcmPlayer.Verify(p => p.ResetAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task OnSpeechCaptureStartingAsync_WhenPlaybackResetFails_DoesNotThrow()
    {
        var playbackFailure = new SpeechErrorException(
            SpeechErrorCode.ProviderFailure,
            "output graph unavailable");
        _pcmPlayer
            .Setup(p => p.ResetAsync(It.IsAny<CancellationToken>()))
            .Returns(new ValueTask(Task.FromException(playbackFailure)));

        _messageBus.Setup(b => b.PublishAsync(It.IsAny<SpeechBargeInTriggered>()))
            .Returns(ValueTask.CompletedTask);

        var handler = CreateHandler();

        await handler.OnSpeechCaptureStartingAsync(CancellationToken.None);

        _coordinator.Verify(c => c.BargeIn(), Times.Once);
    }

    [Fact]
    public async Task OnSpeechCaptureStartingAsync_WhenCallerCancelsPlaybackReset_PropagatesCancellation()
    {
        using var cancellationSource = new CancellationTokenSource();
        cancellationSource.Cancel();

        _pcmPlayer
            .Setup(p => p.ResetAsync(cancellationSource.Token))
            .Returns(new ValueTask(Task.FromCanceled(cancellationSource.Token)));

        _messageBus.Setup(b => b.PublishAsync(It.IsAny<SpeechBargeInTriggered>()))
            .Returns(ValueTask.CompletedTask);

        var handler = CreateHandler();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => handler.OnSpeechCaptureStartingAsync(cancellationSource.Token).AsTask());
        _coordinator.Verify(c => c.BargeIn(), Times.Once);
    }

    [Fact]
    public async Task OnSpeechCaptureStartingAsync_WhenEarconIsPlaying_DoesNotBargeIn()
    {
        var handler = CreateHandler(isEarconPlaying: true);

        await handler.OnSpeechCaptureStartingAsync(CancellationToken.None);

        _coordinator.Verify(c => c.BargeIn(), Times.Never);
        _messageBus.Verify(b => b.PublishAsync(It.IsAny<SpeechBargeInTriggered>()), Times.Never);
        _pcmPlayer.Verify(p => p.ResetAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    private UserSpeechBargeInHandler CreateHandler(bool isEarconPlaying = false)
    {
        var playbackState = new Mock<IEarconPlaybackState>();
        playbackState.SetupGet(state => state.IsPlaying).Returns(isEarconPlaying);

        return new UserSpeechBargeInHandler(
            _coordinator.Object,
            _pcmPlayer.Object,
            SpeechInteractionSignalsTestFactory.Create(_messageBus.Object),
            playbackState.Object,
            NullLogger<UserSpeechBargeInHandler>.Instance);
    }
}

