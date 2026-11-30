using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Sprechen.Speech.Runtime.Tests.Services;

internal static class TextToSpeechPlaybackTestFixture
{
    public static Mock<IPcmAudioPlayer> CreatePcmPlayer()
    {
        var pcmPlayer = new Mock<IPcmAudioPlayer>(MockBehavior.Strict);
        pcmPlayer
            .Setup(player => player.InitializeAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        pcmPlayer
            .Setup(player => player.ResetAsync(It.IsAny<CancellationToken>()))
            .Returns(ValueTask.CompletedTask);
        pcmPlayer
            .Setup(player => player.SetMakeupAsync(It.IsAny<double>(), It.IsAny<CancellationToken>()))
            .Returns(ValueTask.CompletedTask);
        return pcmPlayer;
    }

    public static PcmAudioPlaybackLifecycle CreatePlaybackLifecycle(IPcmAudioPlayer pcmPlayer)
    {
        return new PcmAudioPlaybackLifecycle(
            pcmPlayer,
            NullLogger<PcmAudioPlaybackLifecycle>.Instance);
    }

    public static TextToSpeechPcmStreamPlayer CreatePcmStreamPlayer(IPcmAudioPlayer pcmPlayer)
    {
        return new TextToSpeechPcmStreamPlayer(CreatePlaybackLifecycle(pcmPlayer), new TtsOutputLoudnessMakeup());
    }
}
