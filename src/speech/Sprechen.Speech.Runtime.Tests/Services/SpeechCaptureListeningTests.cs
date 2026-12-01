using Bunit;
using Moq;
using Sprechen.Speech.App.Contracts.Services;
using static Sprechen.Speech.Runtime.Tests.Services.SpeechCaptureClientTestSetup;
using static Sprechen.Speech.Runtime.Tests.Services.SpeechCaptureRecordingArrangement;

namespace Sprechen.Speech.Runtime.Tests.Services;

public sealed class SpeechCaptureListeningTests : TestContext
{
    [Fact]
    public async Task RecordAsync_WhenTextToSpeechRecentlyCompleted_WaitsForPlaybackToSettleBeforeCapturing()
    {
        await using var recording = CreateInjectedRecording(JSInterop);

        var bargeInHandler = CreateBargeInHandler(allowCaptureStarting: true);

        var textToSpeechPlaybackState = new Mock<ITextToSpeechPlaybackState>(MockBehavior.Strict);
        textToSpeechPlaybackState.SetupGet(state => state.IsPlaying).Returns(false);
        textToSpeechPlaybackState
            .SetupSequence(state => state.IsPlayingOrRecentlyCompleted(It.IsAny<TimeSpan>()))
            .Returns(true)
            .Returns(true)
            .Returns(false)
            .Returns(false);

        var (captureClient, browserDebugConsole) = await CreateRecordingClientAsync(
            recording,
            bargeInHandler.Object,
            textToSpeechPlaybackState.Object);
        await using var client = captureClient;

        var recordTask = client.RecordAsync(CancellationToken.None);

        await WaitForCaptureArmedAsync(
            browserDebugConsole,
            SpeechCaptureMode.Listening,
            SpeechCaptureStartContext.AssistantPlaybackRecentlySettledIdle);

        FeedPcmChunks(recording, count: 14, sampleValue: 1400);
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
        var (captureClient, browserDebugConsole) = await CreateRecordingClientAsync(
            recording,
            CreateBargeInHandler().Object,
            CreateTextToSpeechPlaybackState().Object);
        await using var client = captureClient;

        var captureTask = ((IModeAwareSpeechCaptureClient)client).RecordAsync(
            SpeechCaptureMode.Listening,
            TimeSpan.FromMilliseconds(60),
            CancellationToken.None);

        await WaitForCaptureArmedAsync(
            browserDebugConsole, SpeechCaptureMode.Listening, SpeechCaptureStartContext.CleanListening);

        FeedSilenceChunks(recording, count: 4);

        await Assert.ThrowsAsync<NoSpeechDetectedException>(() => captureTask);
    }

    [Fact]
    public async Task RecordAsync_WhenListeningModeDetectsSpeech_DoesNotTriggerBargeInHandler()
    {
        await using var recording = CreateInjectedRecording(JSInterop);
        var bargeInHandler = CreateBargeInHandler();
        var (captureClient, browserDebugConsole) = await CreateRecordingClientAsync(
            recording,
            bargeInHandler.Object,
            CreateTextToSpeechPlaybackState().Object);
        await using var client = captureClient;

        var recordTask = client.RecordAsync(CancellationToken.None);
        await WaitForCaptureArmedAsync(
            browserDebugConsole, SpeechCaptureMode.Listening, SpeechCaptureStartContext.CleanListening);

        FeedSpeechChunks(recording, count: 6);
        FeedClosingSilence(recording, SpeechCaptureMode.Listening);

        var utterance = await recordTask;

        Assert.Equal(SpeechAudioMimeType.Pcm, utterance.MimeType);
        bargeInHandler.Verify(
            handler => handler.OnSpeechCaptureStartingAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }
}
