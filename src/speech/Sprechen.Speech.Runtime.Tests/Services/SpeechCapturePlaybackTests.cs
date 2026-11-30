using Bunit;
using Moq;
using Sprechen.Speech.App.Contracts.Services;
using static Sprechen.Speech.Runtime.Tests.Services.SpeechCaptureClientTestSetup;
using static Sprechen.Speech.Runtime.Tests.Services.SpeechCaptureRecordingArrangement;

namespace Sprechen.Speech.Runtime.Tests.Services;

public sealed class SpeechCapturePlaybackTests : TestContext
{
    [Fact]
    public async Task RecordAsync_WhenPromptInterruptionModeDetectsSpeech_TriggersBargeInHandlerOnce()
    {
        await using var recording = CreateInjectedRecording(JSInterop);
        var (captureClient, browserDebugConsole, bargeInHandler) =
            await CreateRecordingClientWithActivePlaybackAsync(recording, allowCaptureStarting: true);
        await using var client = captureClient;

        const SpeechCaptureMode mode = SpeechCaptureMode.PromptInterruption;
        var recordTask = ((IModeAwareSpeechCaptureClient)client).RecordAsync(mode, CancellationToken.None);
        await WaitForCaptureArmedAsync(browserDebugConsole, mode, SpeechCaptureStartContext.AssistantPlaybackActive);

        FeedSpeechDuringPlayback(recording, mode);

        var utterance = await recordTask;

        Assert.Equal(SpeechAudioMimeType.Pcm, utterance.MimeType);
        Assert.Contains(
            browserDebugConsole.Entries,
            entry => string.Equals(
                entry,
                "speech-capture: record start mode=PromptInterruption silenceDebounceMs=500 startContext=AssistantPlaybackActive bargeInEnabled=True",
                StringComparison.Ordinal));
        bargeInHandler.Verify(
            handler => handler.OnSpeechCaptureStartingAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public Task RecordAsync_WhenPromptInterruptionModeOnlySeesLeakageSpike_DoesNotTriggerBargeInHandler()
        => AssertPlaybackLeakageDoesNotInterruptAsync(static recording =>
        {
            FeedPcmChunks(recording, count: 8, sampleValue: 600);
            recording.OnChunk(CreatePcmChunk(20, sampleValue: 1100));
            FeedPcmChunks(recording, count: 2, sampleValue: 600);
        });

    [Fact]
    public Task RecordAsync_WhenPromptInterruptionModeOnlySeesRisingPromptLeakage_DoesNotTriggerBargeInHandler()
        => AssertPlaybackLeakageDoesNotInterruptAsync(static recording =>
        {
            for (var i = 0; i < 8; i++)
            {
                var sampleValue = (short)(500 + (i * 100));
                recording.OnChunk(CreatePcmChunk(20, sampleValue));
            }

            recording.OnChunk(CreatePcmChunk(20, sampleValue: 1200));
        });

    private async Task AssertPlaybackLeakageDoesNotInterruptAsync(Action<ScriptedMicrophoneRecording> feedLeakage)
    {
        await using var recording = CreateInjectedRecording(JSInterop);
        var (captureClient, browserDebugConsole, bargeInHandler) =
            await CreateRecordingClientWithActivePlaybackAsync(recording);
        await using var client = captureClient;

        const SpeechCaptureMode mode = SpeechCaptureMode.PromptInterruption;
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(1));
        var recordTask = ((IModeAwareSpeechCaptureClient)client).RecordAsync(mode, cts.Token);
        await WaitForCaptureArmedAsync(
            browserDebugConsole,
            mode,
            SpeechCaptureStartContext.AssistantPlaybackActive,
            cts.Token);

        feedLeakage(recording);
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => recordTask);
        Assert.DoesNotContain(
            browserDebugConsole.Entries,
            entry => string.Equals(
                entry,
                "speech-capture: speech onset confirmed; requesting prompt interruption",
                StringComparison.Ordinal));
        bargeInHandler.Verify(
            handler => handler.OnSpeechCaptureStartingAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task RecordAsync_WhenPromptInterruptionDetectionModeDetectsSpeech_DoesNotTriggerBargeInHandler()
    {
        await using var recording = CreateInjectedRecording(JSInterop);
        var (captureClient, browserDebugConsole, bargeInHandler) =
            await CreateRecordingClientWithActivePlaybackAsync(recording);
        await using var client = captureClient;

        const SpeechCaptureMode mode = SpeechCaptureMode.PromptInterruptionDetection;
        var recordTask = ((IModeAwareSpeechCaptureClient)client).RecordAsync(mode, CancellationToken.None);
        await WaitForCaptureArmedAsync(browserDebugConsole, mode, SpeechCaptureStartContext.AssistantPlaybackActive);

        FeedSpeechDuringPlayback(recording, mode);

        var utterance = await recordTask;

        Assert.Equal(SpeechAudioMimeType.Pcm, utterance.MimeType);
        Assert.Contains(
            browserDebugConsole.Entries,
            entry => string.Equals(
                entry,
                "speech-capture: record start mode=PromptInterruptionDetection silenceDebounceMs=500 startContext=AssistantPlaybackActive bargeInEnabled=False",
                StringComparison.Ordinal));
        Assert.Contains(
            browserDebugConsole.Entries,
            entry => string.Equals(
                entry,
                "speech-capture: speech onset confirmed for prompt interruption detection",
                StringComparison.Ordinal));
        bargeInHandler.Verify(
            handler => handler.OnSpeechCaptureStartingAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    private static void FeedSpeechDuringPlayback(ScriptedMicrophoneRecording recording, SpeechCaptureMode mode)
    {
        FeedPcmChunks(recording, count: 8, sampleValue: 600);
        FeedSpeechChunks(recording, count: 6);
        FeedClosingSilence(recording, mode);
    }
}
