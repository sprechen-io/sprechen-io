using Bunit;
using Moq;
using Sprechen.Speech.App.Contracts.Services;
using static Sprechen.Speech.Runtime.Tests.Services.SpeechCaptureClientTestSetup;

namespace Sprechen.Speech.Runtime.Tests.Services;

public sealed class SpeechCaptureListeningTests : TestContext
{
    [Fact]
    public async Task RecordAsync_WhenTextToSpeechRecentlyCompleted_WaitsForPlaybackToSettleBeforeCapturing()
    {
        await using var recording = CreateInjectedRecording(JSInterop);

        var bargeInHandler = new Mock<IUserSpeechBargeInHandler>(MockBehavior.Strict);
        bargeInHandler
            .Setup(handler => handler.OnSpeechCaptureStartingAsync(It.IsAny<CancellationToken>()))
            .Returns(ValueTask.CompletedTask);

        var textToSpeechPlaybackState = new Mock<ITextToSpeechPlaybackState>(MockBehavior.Strict);
        textToSpeechPlaybackState.SetupGet(state => state.IsPlaying).Returns(false);
        textToSpeechPlaybackState
            .SetupSequence(state => state.IsPlayingOrRecentlyCompleted(It.IsAny<TimeSpan>()))
            .Returns(true)
            .Returns(true)
            .Returns(false)
            .Returns(false);

        var browserDebugConsole = await InMemoryBrowserDebugConsole.CreateEnabledAsync();

        await using var client = CreateClient(
            CreateRecorder(recording).Object,
            bargeInHandler.Object,
            textToSpeechPlaybackState.Object,
            browserDebugConsole);

        var recordTask = client.RecordAsync(CancellationToken.None);

        await browserDebugConsole.WaitForEntryAsync(
            "speech-capture: capture armed mode=Listening startContext=AssistantPlaybackRecentlySettledIdle",
            TimeSpan.FromSeconds(1));

        for (var i = 0; i < 14; i++)
        {
            recording.OnChunk(CreatePcmChunk(20, sampleValue: 1400));
        }

        FeedClosingSilence(recording, SpeechCaptureMode.Listening);

        var utterance = await recordTask;

        Assert.Equal(SpeechAudioMimeType.Pcm, utterance.MimeType);
        Assert.Contains(
            browserDebugConsole.Entries,
            entry => string.Equals(
                entry,
                "speech-capture: waiting for recent assistant playback to settle",
                StringComparison.Ordinal));
        Assert.Contains(
            browserDebugConsole.Entries,
            entry => string.Equals(
                entry,
                "speech-capture: recent assistant playback settled",
                StringComparison.Ordinal));
        Assert.Contains(
            browserDebugConsole.Entries,
            entry => string.Equals(
                entry,
                "speech-capture: record start mode=Listening silenceDebounceMs=500 startContext=AssistantPlaybackRecentlySettledIdle bargeInEnabled=False",
                StringComparison.Ordinal));
        textToSpeechPlaybackState.Verify(
            state => state.IsPlayingOrRecentlyCompleted(It.IsAny<TimeSpan>()),
            Times.AtLeast(3));
    }

    [Fact]
    public async Task RecordAsync_WhenInitialSilenceTimeoutOverrideIsProvided_UsesOverrideForNoSpeechDetection()
    {
        await using var recording = CreateInjectedRecording(JSInterop);

        var bargeInHandler = new Mock<IUserSpeechBargeInHandler>(MockBehavior.Strict);
        var textToSpeechPlaybackState = CreateTextToSpeechPlaybackState();

        var browserDebugConsole = await InMemoryBrowserDebugConsole.CreateEnabledAsync();

        await using var client = CreateClient(
            CreateRecorder(recording).Object,
            bargeInHandler.Object,
            textToSpeechPlaybackState.Object,
            browserDebugConsole);

        var captureTask = ((IModeAwareSpeechCaptureClient)client).RecordAsync(
            SpeechCaptureMode.Listening,
            TimeSpan.FromMilliseconds(60),
            CancellationToken.None);

        await browserDebugConsole.WaitForEntryAsync(
            "speech-capture: capture armed mode=Listening startContext=CleanListening",
            TimeSpan.FromSeconds(1));

        recording.OnChunk(CreateSilenceChunkMs(20));
        recording.OnChunk(CreateSilenceChunkMs(20));
        recording.OnChunk(CreateSilenceChunkMs(20));
        recording.OnChunk(CreateSilenceChunkMs(20));

        await Assert.ThrowsAsync<NoSpeechDetectedException>(() => captureTask);
    }

    [Fact]
    public async Task RecordAsync_WhenListeningModeDetectsSpeech_DoesNotTriggerBargeInHandler()
    {
        await using var recording = CreateInjectedRecording(JSInterop);

        var bargeInHandler = new Mock<IUserSpeechBargeInHandler>(MockBehavior.Strict);

        var textToSpeechPlaybackState = CreateTextToSpeechPlaybackState();

        var browserDebugConsole = await InMemoryBrowserDebugConsole.CreateEnabledAsync();

        await using var client = CreateClient(
            CreateRecorder(recording).Object,
            bargeInHandler.Object,
            textToSpeechPlaybackState.Object,
            browserDebugConsole);

        var recordTask = client.RecordAsync(CancellationToken.None);
        await browserDebugConsole.WaitForEntryAsync(
            "speech-capture: capture armed mode=Listening startContext=CleanListening",
            TimeSpan.FromSeconds(1));

        for (var i = 0; i < 6; i++)
        {
            recording.OnChunk(CreateSpeechChunkMs(20));
        }

        FeedClosingSilence(recording, SpeechCaptureMode.Listening);

        var utterance = await recordTask;

        Assert.Equal(SpeechAudioMimeType.Pcm, utterance.MimeType);
        bargeInHandler.Verify(
            handler => handler.OnSpeechCaptureStartingAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }
}
