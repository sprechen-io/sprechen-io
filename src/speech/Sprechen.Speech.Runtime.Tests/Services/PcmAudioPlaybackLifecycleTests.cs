using Moq;

namespace Sprechen.Speech.Runtime.Tests.Services;

public sealed class PcmAudioPlaybackLifecycleTests
{
    [Fact]
    public async Task DrainAsync_ReportsFallbackAdmissionAfterSuccessfulDrain()
    {
        var pcmPlayer = new Mock<IPcmAudioPlayer>(MockBehavior.Strict);
        var draining = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        pcmPlayer.Setup(player => player.DrainAsync(It.IsAny<CancellationToken>()))
            .Returns(new ValueTask(draining.Task));
        var lifecycle = TextToSpeechPlaybackTestFixture.CreatePlaybackLifecycle(pcmPlayer.Object);

        var notified = false;
        var drain = lifecycle.DrainAsync(() => notified = true, CancellationToken.None).AsTask();
        Assert.False(notified);
        draining.SetResult();
        await drain;
        Assert.True(notified);
    }

    [Fact]
    public async Task EnsureInitializedAsync_WhenSampleRateIsUnchanged_InitializesOnlyOnce()
    {
        var pcmPlayer = CreatePlayerAllowingDefaultInitialization();

        var lifecycle = TextToSpeechPlaybackTestFixture.CreatePlaybackLifecycle(pcmPlayer.Object);

        await lifecycle.EnsureInitializedAsync(PcmAudioDefaults.DEFAULT_SAMPLE_RATE_HZ, CancellationToken.None);
        await lifecycle.EnsureInitializedAsync(PcmAudioDefaults.DEFAULT_SAMPLE_RATE_HZ, CancellationToken.None);

        pcmPlayer.Verify(
            player => player.InitializeAsync(PcmAudioDefaults.DEFAULT_SAMPLE_RATE_HZ, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ResetBestEffortAsync_WhenInitializedResetFails_DoesNotThrow()
    {
        var pcmPlayer = CreatePlayerAllowingDefaultInitialization();
        pcmPlayer
            .Setup(player => player.ResetAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("reset failed"));

        var lifecycle = TextToSpeechPlaybackTestFixture.CreatePlaybackLifecycle(pcmPlayer.Object);

        await lifecycle.EnsureInitializedAsync(PcmAudioDefaults.DEFAULT_SAMPLE_RATE_HZ, CancellationToken.None);

        await lifecycle.ResetBestEffortAsync();

        pcmPlayer.Verify(player => player.ResetAsync(CancellationToken.None), Times.Once);
    }

    private static Mock<IPcmAudioPlayer> CreatePlayerAllowingDefaultInitialization()
    {
        var pcmPlayer = new Mock<IPcmAudioPlayer>(MockBehavior.Strict);
        pcmPlayer
            .Setup(player => player.InitializeAsync(PcmAudioDefaults.DEFAULT_SAMPLE_RATE_HZ, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        return pcmPlayer;
    }
}
