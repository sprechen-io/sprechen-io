using Bunit;
using Moq;
using Sprechen.Speech.App.Contracts.Services;
using static Sprechen.Speech.Runtime.Tests.Services.SpeechCaptureClientTestSetup;

namespace Sprechen.Speech.Runtime.Tests.Services;

public sealed class SpeechCapturePlaybackTests : TestContext
{
    [Fact]
    public async Task RecordAsync_WhenPromptInterruptionModeDetectsSpeech_TriggersBargeInHandlerOnce()
    {
        await using var recording = CreateInjectedRecording(JSInterop);

        var bargeInHandler = new Mock<IUserSpeechBargeInHandler>(MockBehavior.Strict);
        bargeInHandler
            .Setup(handler => handler.OnSpeechCaptureStartingAsync(It.IsAny<CancellationToken>()))
            .Returns(ValueTask.CompletedTask);

        var textToSpeechPlaybackState = CreateTextToSpeechPlaybackState(playing: true);

        var browserDebugConsole = await InMemoryBrowserDebugConsole.CreateEnabledAsync();

        await using var client = CreateClient(
            CreateRecorder(recording).Object,
            bargeInHandler.Object,
            textToSpeechPlaybackState.Object,
            browserDebugConsole);

        var recordTask = ((IModeAwareSpeechCaptureClient)client).RecordAsync(
            SpeechCaptureMode.PromptInterruption,
            CancellationToken.None);

        await browserDebugConsole.WaitForEntryAsync(
            "speech-capture: capture armed mode=PromptInterruption startContext=AssistantPlaybackActive",
            TimeSpan.FromSeconds(1));

        for (var i = 0; i < 8; i++)
        {
            recording.OnChunk(CreatePcmChunk(20, sampleValue: 600));
        }

        for (var i = 0; i < 6; i++)
        {
            recording.OnChunk(CreateSpeechChunkMs(20));
        }

        FeedClosingSilence(recording, SpeechCaptureMode.PromptInterruption);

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
    public async Task RecordAsync_WhenPromptInterruptionModeOnlySeesLeakageSpike_DoesNotTriggerBargeInHandler()
    {
        await using var recording = CreateInjectedRecording(JSInterop);

        var bargeInHandler = new Mock<IUserSpeechBargeInHandler>(MockBehavior.Strict);

        var textToSpeechPlaybackState = CreateTextToSpeechPlaybackState(playing: true);

        var browserDebugConsole = await InMemoryBrowserDebugConsole.CreateEnabledAsync();

        await using var client = CreateClient(
            CreateRecorder(recording).Object,
            bargeInHandler.Object,
            textToSpeechPlaybackState.Object,
            browserDebugConsole);

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(1));
        var recordTask = ((IModeAwareSpeechCaptureClient)client).RecordAsync(
            SpeechCaptureMode.PromptInterruption,
            cts.Token);

        await browserDebugConsole.WaitForEntryAsync(
            "speech-capture: capture armed mode=PromptInterruption startContext=AssistantPlaybackActive",
            TimeSpan.FromSeconds(1),
            cts.Token);

        for (var i = 0; i < 8; i++)
        {
            recording.OnChunk(CreatePcmChunk(20, sampleValue: 600));
        }

        recording.OnChunk(CreatePcmChunk(20, sampleValue: 1100));
        recording.OnChunk(CreatePcmChunk(20, sampleValue: 600));
        recording.OnChunk(CreatePcmChunk(20, sampleValue: 600));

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
    public async Task RecordAsync_WhenPromptInterruptionModeOnlySeesRisingPromptLeakage_DoesNotTriggerBargeInHandler()
    {
        await using var recording = CreateInjectedRecording(JSInterop);

        var bargeInHandler = new Mock<IUserSpeechBargeInHandler>(MockBehavior.Strict);

        var textToSpeechPlaybackState = CreateTextToSpeechPlaybackState(playing: true);

        var browserDebugConsole = await InMemoryBrowserDebugConsole.CreateEnabledAsync();

        await using var client = CreateClient(
            CreateRecorder(recording).Object,
            bargeInHandler.Object,
            textToSpeechPlaybackState.Object,
            browserDebugConsole);

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(1));
        var recordTask = ((IModeAwareSpeechCaptureClient)client).RecordAsync(
            SpeechCaptureMode.PromptInterruption,
            cts.Token);

        await browserDebugConsole.WaitForEntryAsync(
            "speech-capture: capture armed mode=PromptInterruption startContext=AssistantPlaybackActive",
            TimeSpan.FromSeconds(1),
            cts.Token);

        for (var i = 0; i < 8; i++)
        {
            var sampleValue = (short)(500 + (i * 100));
            recording.OnChunk(CreatePcmChunk(20, sampleValue));
        }

        recording.OnChunk(CreatePcmChunk(20, sampleValue: 1200));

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

        var bargeInHandler = new Mock<IUserSpeechBargeInHandler>(MockBehavior.Strict);

        var textToSpeechPlaybackState = CreateTextToSpeechPlaybackState(playing: true);

        var browserDebugConsole = await InMemoryBrowserDebugConsole.CreateEnabledAsync();

        await using var client = CreateClient(
            CreateRecorder(recording).Object,
            bargeInHandler.Object,
            textToSpeechPlaybackState.Object,
            browserDebugConsole);

        var recordTask = ((IModeAwareSpeechCaptureClient)client).RecordAsync(
            SpeechCaptureMode.PromptInterruptionDetection,
            CancellationToken.None);

        await browserDebugConsole.WaitForEntryAsync(
            "speech-capture: capture armed mode=PromptInterruptionDetection startContext=AssistantPlaybackActive",
            TimeSpan.FromSeconds(1));

        for (var i = 0; i < 8; i++)
        {
            recording.OnChunk(CreatePcmChunk(20, sampleValue: 600));
        }

        for (var i = 0; i < 6; i++)
        {
            recording.OnChunk(CreateSpeechChunkMs(20));
        }

        FeedClosingSilence(recording, SpeechCaptureMode.PromptInterruptionDetection);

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
}
