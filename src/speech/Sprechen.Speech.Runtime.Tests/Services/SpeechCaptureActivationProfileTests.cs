using Bunit;
using Moq;
using Sprechen.Speech.App.ClientInfrastructure.Services;
using Sprechen.Speech.App.Contracts.Services;
using static Sprechen.Speech.Runtime.Tests.Services.SpeechCaptureClientTestSetup;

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
    public async Task RecordAsync_WhenActivationListeningModeIsUsed_AppliesWakeWordCaptureProfile()
    {
        await using var recording = CreateInjectedRecording(JSInterop);

        var bargeInHandler = new Mock<IUserSpeechBargeInHandler>(MockBehavior.Strict);

        var textToSpeechPlaybackState = CreateTextToSpeechPlaybackState();

        var browserDebugConsole = await InMemoryBrowserDebugConsole.CreateEnabledAsync();

        await using var client = CreateClient(
            CreateRecorder(recording).Object,
            bargeInHandler.Object,
            textToSpeechPlaybackState.Object,
            browserDebugConsole,
            ActivationOptions);

        var recordTask = ((IModeAwareSpeechCaptureClient)client).RecordAsync(
            SpeechCaptureMode.ActivationListening,
            CancellationToken.None);

        await browserDebugConsole.WaitForEntryAsync(
            "speech-capture: capture armed mode=ActivationListening startContext=CleanListening",
            TimeSpan.FromSeconds(1));

        for (var i = 0; i < 9; i++)
        {
            recording.OnChunk(CreateSpeechChunkMs(20));
        }

        Assert.False(recordTask.IsCompleted);

        recording.OnChunk(CreateSpeechChunkMs(20));
        for (var i = 0; i < 60; i++)
        {
            recording.OnChunk(CreateSilenceChunkMs(20));
        }

        var utterance = await recordTask;

        Assert.Equal(SpeechAudioMimeType.Pcm, utterance.MimeType);
        Assert.True(utterance.Chunks.Count >= 10);
        Assert.Contains(
            browserDebugConsole.Entries,
            entry => string.Equals(
                entry,
                "speech-capture: record start mode=ActivationListening silenceDebounceMs=900 startContext=CleanListening bargeInEnabled=False",
                StringComparison.Ordinal));
    }

    [Fact]
    public async Task RecordAsync_WhenActivationListeningContinuationModeIsUsed_AppliesContinuationCaptureProfile()
    {
        await using var recording = CreateInjectedRecording(JSInterop);

        var bargeInHandler = new Mock<IUserSpeechBargeInHandler>(MockBehavior.Strict);

        var textToSpeechPlaybackState = CreateTextToSpeechPlaybackState();

        var browserDebugConsole = await InMemoryBrowserDebugConsole.CreateEnabledAsync();

        await using var client = CreateClient(
            CreateRecorder(recording).Object,
            bargeInHandler.Object,
            textToSpeechPlaybackState.Object,
            browserDebugConsole,
            ActivationOptions);

        var recordTask = ((IModeAwareSpeechCaptureClient)client).RecordAsync(
            SpeechCaptureMode.ActivationListeningContinuation,
            CancellationToken.None);

        await browserDebugConsole.WaitForEntryAsync(
            "speech-capture: capture armed mode=ActivationListeningContinuation startContext=CleanListening",
            TimeSpan.FromSeconds(1));

        for (var i = 0; i < 15; i++)
        {
            recording.OnChunk(CreateSpeechChunkMs(20));
        }

        Assert.False(recordTask.IsCompleted);

        recording.OnChunk(CreateSpeechChunkMs(20));
        for (var i = 0; i < 60; i++)
        {
            recording.OnChunk(CreateSilenceChunkMs(20));
        }

        var utterance = await recordTask;

        Assert.Equal(SpeechAudioMimeType.Pcm, utterance.MimeType);
        Assert.True(utterance.Chunks.Count >= 16);
        Assert.Contains(
            browserDebugConsole.Entries,
            entry => string.Equals(
                entry,
                "speech-capture: record start mode=ActivationListeningContinuation silenceDebounceMs=500 startContext=CleanListening bargeInEnabled=False",
                StringComparison.Ordinal));
    }
}
