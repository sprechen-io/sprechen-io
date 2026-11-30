using Moq;

namespace Sprechen.Speech.Runtime.Tests.Services;

[Collection(nameof(AssistantPlaybackCoordinatorTests))]
public sealed class AssistantPlaybackCoordinatorTests
{
    private readonly AssistantPlaybackCoordinatorTestSetup _playback = new();

    [Fact]
    public async Task ResolveCaptureStartContextAsync_NoPlaybackActive_ReturnsCleanListening()
    {
        var result = await _playback.ResolveCaptureStartContextAsync(SpeechCaptureMode.Listening);

        Assert.Equal(SpeechCaptureStartContext.CleanListening, result.Context);
    }

    [Fact]
    public async Task ResolveCaptureStartContextAsync_ContinuationMode_WhenNoPlayback_ReturnsCleanListening()
    {
        var result = await _playback.ResolveCaptureStartContextAsync(SpeechCaptureMode.ListeningContinuation);

        Assert.Equal(SpeechCaptureStartContext.CleanListening, result.Context);
    }

    [Fact]
    public async Task ResolveCaptureStartContextAsync_PromptInterruption_WhenTtsActive_ReturnsAssistantPlaybackActive()
    {
        _playback.SetTtsPlayback(isPlaying: true, recentlyCompleted: true);
        var result = await _playback.ResolveCaptureStartContextAsync(SpeechCaptureMode.PromptInterruption);

        Assert.Equal(SpeechCaptureStartContext.AssistantPlaybackActive, result.Context);
    }

    [Fact]
    public async Task ResolveCaptureStartContextAsync_PromptInterruption_WhenRecentlyCompleted_ReturnsContinuation()
    {
        _playback.SetTtsPlayback(isPlaying: false, recentlyCompleted: true);
        var result = await _playback.ResolveCaptureStartContextAsync(SpeechCaptureMode.PromptInterruption);

        Assert.Equal(SpeechCaptureStartContext.AssistantPlaybackRecentlySettledContinuation, result.Context);
    }

    [Fact]
    public async Task ResolveCaptureStartContextAsync_PromptInterruption_WhenNoPlayback_ReturnsCleanListening()
    {
        var result = await _playback.ResolveCaptureStartContextAsync(SpeechCaptureMode.PromptInterruption);

        Assert.Equal(SpeechCaptureStartContext.CleanListening, result.Context);
    }

    [Fact]
    public async Task ResolveCaptureStartContextAsync_EarconPlaying_WaitsAndReturnsContinuationContext()
    {
        _playback.StartEarcon();
        var result = await _playback.ResolveCaptureStartContextAsync(SpeechCaptureMode.Listening);

        Assert.Equal(SpeechCaptureStartContext.AssistantPlaybackRecentlySettledIdle, result.Context);
        _playback.Earcon.Verify(s => s.WaitForIdleAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ResolveCaptureStartContextAsync_ContinuationMode_WhenEarconWasPlaying_ReturnsContinuationContext()
    {
        _playback.StartEarcon();
        var result = await _playback.ResolveCaptureStartContextAsync(SpeechCaptureMode.ListeningContinuation);

        Assert.Equal(SpeechCaptureStartContext.AssistantPlaybackRecentlySettledContinuation, result.Context);
    }
}
