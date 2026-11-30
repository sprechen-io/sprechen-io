using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using static Sprechen.Speech.Runtime.Tests.Services.AssistantPlaybackCoordinatorTestSetup;

namespace Sprechen.Speech.Runtime.Tests.Services;

[Collection(nameof(AssistantPlaybackCoordinatorTests))]
public sealed class AssistantPlaybackCoordinatorTests
{
    [Fact]
    public async Task ResolveCaptureStartContextAsync_NoPlaybackActive_ReturnsCleanListening()
    {
        var earcon = CreateIdleEarconState();
        var tts = CreateIdleTtsState();
        var coordinator = CreateCoordinator(earcon.Object, tts.Object);
        var behavior = SpeechCaptureModeBehavior.For(SpeechCaptureMode.Listening);

        var result = await coordinator.ResolveCaptureStartContextAsync(behavior, CancellationToken.None);

        Assert.Equal(SpeechCaptureStartContext.CleanListening, result.Context);
    }

    [Fact]
    public async Task ResolveCaptureStartContextAsync_ContinuationMode_WhenNoPlayback_ReturnsCleanListening()
    {
        var earcon = CreateIdleEarconState();
        var tts = CreateIdleTtsState();
        var coordinator = CreateCoordinator(earcon.Object, tts.Object);
        var behavior = SpeechCaptureModeBehavior.For(SpeechCaptureMode.ListeningContinuation);

        var result = await coordinator.ResolveCaptureStartContextAsync(behavior, CancellationToken.None);

        Assert.Equal(SpeechCaptureStartContext.CleanListening, result.Context);
    }

    [Fact]
    public async Task ResolveCaptureStartContextAsync_PromptInterruption_WhenTtsActive_ReturnsAssistantPlaybackActive()
    {
        var earcon = CreateIdleEarconState();
        var tts = new Mock<ITextToSpeechPlaybackState>(MockBehavior.Strict);
        tts.SetupGet(s => s.IsPlaying).Returns(true);
        tts.Setup(s => s.IsPlayingOrRecentlyCompleted(It.IsAny<TimeSpan>())).Returns(true);
        var coordinator = CreateCoordinator(earcon.Object, tts.Object);
        var behavior = SpeechCaptureModeBehavior.For(SpeechCaptureMode.PromptInterruption);

        var result = await coordinator.ResolveCaptureStartContextAsync(behavior, CancellationToken.None);

        Assert.Equal(SpeechCaptureStartContext.AssistantPlaybackActive, result.Context);
    }

    [Fact]
    public async Task ResolveCaptureStartContextAsync_PromptInterruption_WhenRecentlyCompleted_ReturnsContinuation()
    {
        var earcon = CreateIdleEarconState();
        var tts = new Mock<ITextToSpeechPlaybackState>(MockBehavior.Strict);
        tts.SetupGet(s => s.IsPlaying).Returns(false);
        tts.Setup(s => s.IsPlayingOrRecentlyCompleted(It.IsAny<TimeSpan>())).Returns(true);
        var coordinator = CreateCoordinator(earcon.Object, tts.Object);
        var behavior = SpeechCaptureModeBehavior.For(SpeechCaptureMode.PromptInterruption);

        var result = await coordinator.ResolveCaptureStartContextAsync(behavior, CancellationToken.None);

        Assert.Equal(SpeechCaptureStartContext.AssistantPlaybackRecentlySettledContinuation, result.Context);
    }

    [Fact]
    public async Task ResolveCaptureStartContextAsync_PromptInterruption_WhenNoPlayback_ReturnsCleanListening()
    {
        var earcon = CreateIdleEarconState();
        var tts = CreateIdleTtsState();
        var coordinator = CreateCoordinator(earcon.Object, tts.Object);
        var behavior = SpeechCaptureModeBehavior.For(SpeechCaptureMode.PromptInterruption);

        var result = await coordinator.ResolveCaptureStartContextAsync(behavior, CancellationToken.None);

        Assert.Equal(SpeechCaptureStartContext.CleanListening, result.Context);
    }

    [Fact]
    public async Task ResolveCaptureStartContextAsync_EarconPlaying_WaitsAndReturnsContinuationContext()
    {
        var earcon = new Mock<IEarconPlaybackState>(MockBehavior.Strict);
        var earconPlaying = true;
        earcon.SetupGet(s => s.IsPlaying).Returns(() => earconPlaying);
        earcon.Setup(s => s.IsPlayingOrRecentlyCompleted(It.IsAny<TimeSpan>())).Returns(false);
        earcon.Setup(s => s.WaitForIdleAsync(It.IsAny<CancellationToken>()))
            .Returns(() =>
            {
                earconPlaying = false;
                return Task.CompletedTask;
            });
        var tts = CreateIdleTtsState();
        var coordinator = CreateCoordinator(earcon.Object, tts.Object);
        var behavior = SpeechCaptureModeBehavior.For(SpeechCaptureMode.Listening);

        var result = await coordinator.ResolveCaptureStartContextAsync(behavior, CancellationToken.None);

        Assert.Equal(SpeechCaptureStartContext.AssistantPlaybackRecentlySettledIdle, result.Context);
        earcon.Verify(s => s.WaitForIdleAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ResolveCaptureStartContextAsync_ContinuationMode_WhenEarconWasPlaying_ReturnsContinuationContext()
    {
        var earcon = new Mock<IEarconPlaybackState>(MockBehavior.Strict);
        var earconPlaying = true;
        earcon.SetupGet(s => s.IsPlaying).Returns(() => earconPlaying);
        earcon.Setup(s => s.IsPlayingOrRecentlyCompleted(It.IsAny<TimeSpan>())).Returns(false);
        earcon.Setup(s => s.WaitForIdleAsync(It.IsAny<CancellationToken>()))
            .Returns(() =>
            {
                earconPlaying = false;
                return Task.CompletedTask;
            });
        var tts = CreateIdleTtsState();
        var coordinator = CreateCoordinator(earcon.Object, tts.Object);
        var behavior = SpeechCaptureModeBehavior.For(SpeechCaptureMode.ListeningContinuation);

        var result = await coordinator.ResolveCaptureStartContextAsync(behavior, CancellationToken.None);

        Assert.Equal(SpeechCaptureStartContext.AssistantPlaybackRecentlySettledContinuation, result.Context);
    }
}

internal static class AssistantPlaybackCoordinatorTestSetup
{
    internal static Mock<IEarconPlaybackState> CreateIdleEarconState()
    {
        var mock = new Mock<IEarconPlaybackState>(MockBehavior.Strict);
        mock.SetupGet(s => s.IsPlaying).Returns(false);
        mock.Setup(s => s.IsPlayingOrRecentlyCompleted(It.IsAny<TimeSpan>())).Returns(false);
        return mock;
    }

    internal static Mock<ITextToSpeechPlaybackState> CreateIdleTtsState()
    {
        var mock = new Mock<ITextToSpeechPlaybackState>(MockBehavior.Strict);
        mock.SetupGet(s => s.IsPlaying).Returns(false);
        mock.Setup(s => s.IsPlayingOrRecentlyCompleted(It.IsAny<TimeSpan>())).Returns(false);
        return mock;
    }

    internal static AssistantPlaybackCoordinator CreateCoordinator(
        IEarconPlaybackState earconPlaybackState,
        ITextToSpeechPlaybackState textToSpeechPlaybackState,
        SpeechCaptureClientOptions? options = null,
        SpeechSampleRing? sampleRing = null)
    {
        var browserDebugConsole = new InMemoryBrowserDebugConsole();
        return new AssistantPlaybackCoordinator(
            earconPlaybackState,
            textToSpeechPlaybackState,
            Options.Create(options ?? new SpeechCaptureClientOptions()),
            sampleRing ?? new InMemorySpeechSampleRing(maxLookbackMs: 5_000),
            browserDebugConsole,
            NullLogger<AssistantPlaybackCoordinator>.Instance);
    }
}
