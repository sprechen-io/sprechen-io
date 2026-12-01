using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Sprechen.Speech.Runtime.Tests.Services;

internal sealed class AssistantPlaybackCoordinatorTestSetup
{
    private readonly Mock<ITextToSpeechPlaybackState> _tts = new(MockBehavior.Strict);

    public Mock<IEarconPlaybackState> Earcon { get; } = new(MockBehavior.Strict);

    public InMemorySpeechSampleRing Ring { get; } = new(maxLookbackMs: 5_000);

    public AssistantPlaybackCoordinatorTestSetup()
    {
        Earcon.SetupGet(state => state.IsPlaying).Returns(false);
        Earcon.Setup(state => state.IsPlayingOrRecentlyCompleted(It.IsAny<TimeSpan>())).Returns(false);
        SetTtsPlayback(isPlaying: false, recentlyCompleted: false);
    }

    public void StartEarcon(Action? beforeIdle = null)
    {
        var playing = true;
        Earcon.SetupGet(state => state.IsPlaying).Returns(() => playing);
        Earcon.Setup(state => state.WaitForIdleAsync(It.IsAny<CancellationToken>()))
            .Returns(() =>
            {
                beforeIdle?.Invoke();
                playing = false;
                return Task.CompletedTask;
            });
    }

    public void SetEarconRecentlyCompleted()
    {
        Earcon.SetupSequence(state => state.IsPlayingOrRecentlyCompleted(It.IsAny<TimeSpan>()))
            .Returns(true)
            .Returns(false);
    }

    public void SetTtsPlayback(bool isPlaying, bool recentlyCompleted)
    {
        _tts.SetupGet(state => state.IsPlaying).Returns(isPlaying);
        _tts.Setup(state => state.IsPlayingOrRecentlyCompleted(It.IsAny<TimeSpan>())).Returns(recentlyCompleted);
    }

    public Task<CaptureStartResolution> ResolveCaptureStartContextAsync(SpeechCaptureMode mode)
    {
        var coordinator = new AssistantPlaybackCoordinator(
            Earcon.Object,
            _tts.Object,
            Options.Create(new SpeechCaptureClientOptions()),
            Ring,
            new InMemoryBrowserDebugConsole(),
            NullLogger<AssistantPlaybackCoordinator>.Instance);
        var behavior = SpeechCaptureModeBehavior.For(mode);

        return coordinator.ResolveCaptureStartContextAsync(behavior, CancellationToken.None);
    }
}
