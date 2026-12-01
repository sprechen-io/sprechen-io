using Bunit;
using Sprechen.Speech.App.ClientInfrastructure.Services;
using Sprechen.Speech.App.Contracts.Services;
using static Sprechen.Speech.Runtime.Tests.Services.SpeechCaptureClientTestSetup;
using static Sprechen.Speech.Runtime.Tests.Services.SpeechCaptureRecordingArrangement;

namespace Sprechen.Speech.Runtime.Tests.Services;

public sealed class SpeechCaptureActivationProfileTests : TestContext
{
    private static CaptureClientTestOptions ActivationOptions => new()
    {
        Segmenter = new PcmSpeechCaptureSegmenterOptions
        {
            SpeechStartConfirmation = TimeSpan.FromMilliseconds(120),
            MaxUtteranceDuration = TimeSpan.FromSeconds(5),
        },
    };

    [Fact]
    public Task RecordAsync_WhenActivationListeningModeIsUsed_AppliesWakeWordCaptureProfile()
        => AssertActivationProfileAsync(
            SpeechCaptureMode.ActivationListening,
            confirmationChunks: 10,
            silenceDebounceMs: 900);

    [Fact]
    public Task RecordAsync_WhenActivationListeningContinuationModeIsUsed_AppliesContinuationCaptureProfile()
        => AssertActivationProfileAsync(
            SpeechCaptureMode.ActivationListeningContinuation,
            confirmationChunks: 16,
            silenceDebounceMs: 500);

    private async Task AssertActivationProfileAsync(
        SpeechCaptureMode mode,
        int confirmationChunks,
        int silenceDebounceMs)
    {
        await using var recording = CreateInjectedRecording(JSInterop);
        var (captureClient, browserDebugConsole) = await CreateRecordingClientAsync(
            recording,
            CreateBargeInHandler().Object,
            CreateTextToSpeechPlaybackState().Object,
            ActivationOptions);
        await using var client = captureClient;

        var recordTask = ((IModeAwareSpeechCaptureClient)client).RecordAsync(mode, CancellationToken.None);
        await WaitForCaptureArmedAsync(browserDebugConsole, mode, SpeechCaptureStartContext.CleanListening);

        FeedSpeechChunks(recording, confirmationChunks - 1);
        Assert.False(recordTask.IsCompleted);

        recording.OnChunk(CreateSpeechChunkMs(20));
        FeedSilenceChunks(recording, count: 60);

        var utterance = await recordTask;

        Assert.Equal(SpeechAudioMimeType.Pcm, utterance.MimeType);
        Assert.True(utterance.Chunks.Count >= confirmationChunks);
        Assert.Contains(
            browserDebugConsole.Entries,
            entry => string.Equals(
                entry,
                $"speech-capture: record start mode={mode} silenceDebounceMs={silenceDebounceMs} startContext=CleanListening bargeInEnabled=False",
                StringComparison.Ordinal));
    }
}
