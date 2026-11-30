using System.Diagnostics;
using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using AppRecognitionProfile = Sprechen.Speech.App.Contracts.Services.RecognitionProfile;
using AppSpeechTranscript = Sprechen.Speech.App.Contracts.Services.SpeechTranscript;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandSpeechServiceFixture;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandSpeechServiceTestCollection))]
public sealed class FormVoiceCommandSpeechServicePlaybackTests
{
    [Fact]
    public async Task CaptureTranscriptAsync_WhenBargeInDisabled_WaitsForPromptCompletionBeforeRecording()
    {
        var messageBus = new SynchronousClientMessageBus();
        var utterance = CreateUtterance();
        var promptCompleted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var order = new List<string>();

        var speechClient = new Mock<ISpeechInputClient>(MockBehavior.Strict);
        speechClient
            .Setup(s => s.SpeechToTextAsync(utterance, "de", It.IsAny<Sprechen.Speech.App.Contracts.Services.RecognitionProfile>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AppSpeechTranscript("hallo", null));

        var textToSpeechPlayer = new Mock<ITextToSpeechPlayer>(MockBehavior.Strict);
        textToSpeechPlayer
            .Setup(t => t.SpeakAsync("Bitte sprechen", "de", It.IsAny<double>(), It.IsAny<CancellationToken>()))
            .Returns(async () =>
            {
                order.Add("prompt:start");
                await promptCompleted.Task.ConfigureAwait(false);
                order.Add("prompt:end");
            });

        var recordingService = new Mock<IFormVoiceCommandRecordingService>(MockBehavior.Strict);
        recordingService
            .Setup(r => r.RecordUntilSpeechAsync(
                SpeechCaptureMode.Listening,
                It.IsAny<VoiceDialogSettings>(),
                It.IsAny<SampleCursor?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                order.Add("record");
                return utterance;
            });

        var service = CreateService(
            messageBus,
            speechClient.Object,
            textToSpeechPlayer.Object,
            recordingService.Object);

        var captureTask = service.CaptureTranscriptAsync(
            "Bitte sprechen",
            "de",
            CreateCaptureSettings(new VoiceDialogSettings { AllowBargeIn = false }),
            onStartListening: static () => { },
            telemetryContext: null,
            AppRecognitionProfile.Conversational,
            keyterms: null,
            CancellationToken.None);

        await Task.Yield();

        Assert.Equal(["prompt:start"], order);
        recordingService.Verify(
            r => r.RecordUntilSpeechAsync(
                It.IsAny<SpeechCaptureMode>(),
                It.IsAny<VoiceDialogSettings>(),
                It.IsAny<SampleCursor?>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        promptCompleted.TrySetResult();

        var result = await captureTask;

        Assert.Equal("hallo", result.Transcript);
        Assert.Equal(["prompt:start", "prompt:end", "record"], order);
        speechClient.VerifyAll();
        textToSpeechPlayer.VerifyAll();
        recordingService.VerifyAll();
    }

    [Fact]
    public async Task CaptureTranscriptAsync_WhenBargeInEnabled_StartsRecordingBeforePromptCompletes()
    {
        var messageBus = new SynchronousClientMessageBus();
        var utterance = CreateUtterance();
        var promptCompleted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var recordingStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var speechClient = new Mock<ISpeechInputClient>(MockBehavior.Strict);
        speechClient
            .Setup(s => s.SpeechToTextAsync(utterance, "de", It.IsAny<Sprechen.Speech.App.Contracts.Services.RecognitionProfile>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AppSpeechTranscript("hallo", null));

        var textToSpeechPlayer = new Mock<ITextToSpeechPlayer>(MockBehavior.Strict);
        textToSpeechPlayer
            .Setup(t => t.SpeakAsync("Bitte sprechen", "de", It.IsAny<double>(), It.IsAny<CancellationToken>()))
            .Returns(() => promptCompleted.Task);

        var recordingService = new Mock<IFormVoiceCommandRecordingService>(MockBehavior.Strict);
        recordingService
            .Setup(r => r.RecordUntilSpeechAsync(
                SpeechCaptureMode.PromptInterruption,
                It.IsAny<VoiceDialogSettings>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                recordingStarted.TrySetResult();
                return utterance;
            });

        var service = CreateService(
            messageBus,
            speechClient.Object,
            textToSpeechPlayer.Object,
            recordingService.Object);

        var listeningStarted = false;

        var captureTask = service.CaptureTranscriptAsync(
            "Bitte sprechen",
            "de",
            CreateCaptureSettings(new VoiceDialogSettings { AllowBargeIn = true }, pauseAfterPromptMs: 250),
            () => listeningStarted = true,
            telemetryContext: null,
            AppRecognitionProfile.Conversational,
            keyterms: null,
            CancellationToken.None);

        await recordingStarted.Task.WaitAsync(TimeSpan.FromSeconds(1));

        Assert.True(listeningStarted);
        Assert.False(captureTask.IsCompleted);

        promptCompleted.TrySetResult();

        var result = await captureTask;

        Assert.Equal("hallo", result.Transcript);
        speechClient.VerifyAll();
        textToSpeechPlayer.VerifyAll();
        recordingService.VerifyAll();
    }

    [Fact]
    public async Task CaptureTranscriptAsync_WhenPauseAfterPromptConfigured_WaitsBeforeRecording()
    {
        var messageBus = new SynchronousClientMessageBus();
        var utterance = CreateUtterance();
        var recordingStarted = new TaskCompletionSource<TimeSpan>(TaskCreationOptions.RunContinuationsAsynchronously);

        var speechClient = new Mock<ISpeechInputClient>(MockBehavior.Strict);
        speechClient
            .Setup(s => s.SpeechToTextAsync(utterance, "de", It.IsAny<Sprechen.Speech.App.Contracts.Services.RecognitionProfile>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AppSpeechTranscript("hallo", null));

        var textToSpeechPlayer = CreateCompletedPromptPlayer("Bitte sprechen", "de");

        var recordingService = new Mock<IFormVoiceCommandRecordingService>(MockBehavior.Strict);
        var stopwatch = Stopwatch.StartNew();
        recordingService
            .Setup(r => r.RecordUntilSpeechAsync(
                SpeechCaptureMode.Listening,
                It.IsAny<VoiceDialogSettings>(),
                It.IsAny<SampleCursor?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                recordingStarted.TrySetResult(stopwatch.Elapsed);
                return utterance;
            });

        var service = CreateService(
            messageBus,
            speechClient.Object,
            textToSpeechPlayer.Object,
            recordingService.Object);

        var captureTask = service.CaptureTranscriptAsync(
            "Bitte sprechen",
            "de",
            CreateCaptureSettings(new VoiceDialogSettings { AllowBargeIn = false }, pauseAfterPromptMs: 150),
            onStartListening: static () => { },
            telemetryContext: null,
            AppRecognitionProfile.Conversational,
            keyterms: null,
            CancellationToken.None);

        var startedAfter = await recordingStarted.Task.WaitAsync(TimeSpan.FromSeconds(2));
        var result = await captureTask;

        Assert.Equal("hallo", result.Transcript);
        Assert.True(startedAfter >= TimeSpan.FromMilliseconds(100), $"Recording started too early after {startedAfter.TotalMilliseconds} ms.");
        speechClient.VerifyAll();
        textToSpeechPlayer.VerifyAll();
        recordingService.VerifyAll();
    }

    [Fact]
    public async Task CaptureTranscriptAsync_WhenCancelledDuringPauseAfterPrompt_DoesNotStartRecording()
    {
        var messageBus = new SynchronousClientMessageBus();
        using var cancellationTokenSource = new CancellationTokenSource();

        var speechClient = new Mock<ISpeechInputClient>(MockBehavior.Strict);

        var textToSpeechPlayer = CreateCompletedPromptPlayer("Bitte sprechen", "de");

        var recordingService = new Mock<IFormVoiceCommandRecordingService>(MockBehavior.Strict);

        var service = CreateService(
            messageBus,
            speechClient.Object,
            textToSpeechPlayer.Object,
            recordingService.Object);

        var captureTask = service.CaptureTranscriptAsync(
            "Bitte sprechen",
            "de",
            CreateCaptureSettings(new VoiceDialogSettings { AllowBargeIn = false }, pauseAfterPromptMs: 1000),
            onStartListening: static () => { },
            telemetryContext: null,
            AppRecognitionProfile.Conversational,
            keyterms: null,
            cancellationTokenSource.Token);

        await Task.Yield();
        cancellationTokenSource.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => captureTask);
        speechClient.VerifyNoOtherCalls();
        textToSpeechPlayer.VerifyAll();
        recordingService.Verify(
            r => r.RecordUntilSpeechAsync(
                It.IsAny<SpeechCaptureMode>(),
                It.IsAny<VoiceDialogSettings>(),
                It.IsAny<SampleCursor?>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ReplayBuffer_RecordsSpokenFeedbackButNotTheCaptureReprompt()
    {
        var messageBus = new SynchronousClientMessageBus();
        var utterance = CreateUtterance();

        var speechClient = new Mock<ISpeechInputClient>(MockBehavior.Strict);
        speechClient
            .Setup(s => s.SpeechToTextAsync(utterance, "de", It.IsAny<Sprechen.Speech.App.Contracts.Services.RecognitionProfile>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AppSpeechTranscript("12345", 90));

        var textToSpeechPlayer = new Mock<ITextToSpeechPlayer>(MockBehavior.Loose);
        textToSpeechPlayer
            .Setup(t => t.SpeakAsync(It.IsAny<string>(), "de", It.IsAny<double>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var recordingService = CreateListeningRecorder(utterance);

        var replayBuffer = new FormVoiceCommandSpokenOutputReplayBuffer();
        var service = CreateService(
            messageBus,
            speechClient.Object,
            textToSpeechPlayer.Object,
            recordingService.Object,
            replayBuffer: replayBuffer);

        // Die erneute Feldfrage darf die gespeicherte Validierungsmeldung nicht verdrängen,
        // damit repeat weiterhin diese Fehlermeldung ausgibt.
        await service.SpeakSafeAsync(
            "Die Postleitzahl ist ungueltig.",
            "de",
            new VoiceDialogSettings(),
            CancellationToken.None);

        Assert.Equal("Die Postleitzahl ist ungueltig.", replayBuffer.LastSpokenOutput);

        await service.CaptureTranscriptAsync(
            "Postleitzahl?",
            "de",
            CreateCaptureSettings(new VoiceDialogSettings { AllowBargeIn = false }),
            onStartListening: static () => { },
            telemetryContext: null,
            AppRecognitionProfile.Conversational,
            keyterms: null,
            CancellationToken.None);

        Assert.Equal("Die Postleitzahl ist ungueltig.", replayBuffer.LastSpokenOutput);
    }
}
