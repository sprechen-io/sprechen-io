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
        var utterance = CreateUtterance();
        var promptCompleted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var order = new List<string>();

        var speechClient = new Mock<ISpeechInputClient>(MockBehavior.Strict);
        SetupRecognition(speechClient, utterance)
            .ReturnsAsync(new AppSpeechTranscript("hallo", null));

        var textToSpeechPlayer = CreatePromptPlayer(CapturePrompt, CaptureLanguage, async () =>
        {
            order.Add("prompt:start");
            await promptCompleted.Task.ConfigureAwait(false);
            order.Add("prompt:end");
        });

        var recordingService = new Mock<IFormVoiceCommandRecordingService>(MockBehavior.Strict);
        SetupListeningRecording(recordingService).ReturnsAsync(() =>
        {
            order.Add("record");
            return utterance;
        });

        var service = CreateCaptureService(speechClient.Object, textToSpeechPlayer.Object, recordingService.Object);

        var captureTask = CapturePromptAsync(
            service,
            CreateCaptureSettings(new VoiceDialogSettings { AllowBargeIn = false }));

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
        var utterance = CreateUtterance();
        var promptCompleted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var recordingStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var speechClient = new Mock<ISpeechInputClient>(MockBehavior.Strict);
        SetupRecognition(speechClient, utterance)
            .ReturnsAsync(new AppSpeechTranscript("hallo", null));

        var textToSpeechPlayer = CreatePromptPlayer(CapturePrompt, CaptureLanguage, () => promptCompleted.Task);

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

        var service = CreateCaptureService(speechClient.Object, textToSpeechPlayer.Object, recordingService.Object);

        var listeningStarted = false;

        var captureTask = CapturePromptAsync(
            service,
            CreateCaptureSettings(new VoiceDialogSettings { AllowBargeIn = true }, pauseAfterPromptMs: 250),
            () => listeningStarted = true);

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
        var utterance = CreateUtterance();
        var recordingStarted = new TaskCompletionSource<TimeSpan>(TaskCreationOptions.RunContinuationsAsynchronously);

        var speechClient = new Mock<ISpeechInputClient>(MockBehavior.Strict);
        SetupRecognition(speechClient, utterance)
            .ReturnsAsync(new AppSpeechTranscript("hallo", null));

        var textToSpeechPlayer = CreateCompletedPromptPlayer(CapturePrompt, CaptureLanguage);

        var recordingService = new Mock<IFormVoiceCommandRecordingService>(MockBehavior.Strict);
        var stopwatch = Stopwatch.StartNew();
        SetupListeningRecording(recordingService).ReturnsAsync(() =>
        {
            recordingStarted.TrySetResult(stopwatch.Elapsed);
            return utterance;
        });

        var service = CreateCaptureService(speechClient.Object, textToSpeechPlayer.Object, recordingService.Object);

        var captureTask = CapturePromptAsync(
            service,
            CreateCaptureSettings(new VoiceDialogSettings { AllowBargeIn = false }, pauseAfterPromptMs: 150));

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
        using var cancellationTokenSource = new CancellationTokenSource();

        var speechClient = new Mock<ISpeechInputClient>(MockBehavior.Strict);

        var textToSpeechPlayer = CreateCompletedPromptPlayer(CapturePrompt, CaptureLanguage);

        var recordingService = new Mock<IFormVoiceCommandRecordingService>(MockBehavior.Strict);

        var service = CreateCaptureService(speechClient.Object, textToSpeechPlayer.Object, recordingService.Object);

        var captureTask = CapturePromptAsync(
            service,
            CreateCaptureSettings(new VoiceDialogSettings { AllowBargeIn = false }, pauseAfterPromptMs: 1000),
            cancellationToken: cancellationTokenSource.Token);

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
        var utterance = CreateUtterance();

        var speechClient = new Mock<ISpeechInputClient>(MockBehavior.Strict);
        SetupRecognition(speechClient, utterance)
            .ReturnsAsync(new AppSpeechTranscript("12345", 90));

        var textToSpeechPlayer = new Mock<ITextToSpeechPlayer>(MockBehavior.Loose);
        textToSpeechPlayer
            .Setup(t => t.SpeakAsync(It.IsAny<string>(), "de", It.IsAny<double>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var recordingService = CreateListeningRecorder(utterance);

        var replayBuffer = new FormVoiceCommandSpokenOutputReplayBuffer();
        var service = CreateCaptureService(speechClient.Object, textToSpeechPlayer.Object, recordingService.Object, replayBuffer);

        // Die erneute Feldfrage darf die gespeicherte Validierungsmeldung nicht verdrängen,
        // damit repeat weiterhin diese Fehlermeldung ausgibt.
        await service.SpeakSafeAsync(
            "Die Postleitzahl ist ungueltig.",
            "de",
            new VoiceDialogSettings(),
            CancellationToken.None);

        Assert.Equal("Die Postleitzahl ist ungueltig.", replayBuffer.LastSpokenOutput);

        await service.CaptureTranscriptAsync(
                new FormValueCaptureRequest
                {
                    Prompt = "Postleitzahl?",
                    IsoCode = "de",
                    CaptureSettings = CreateCaptureSettings(new VoiceDialogSettings { AllowBargeIn = false }),
                    OnStartListening = static () => { },
                    TelemetryContext = null,
                    RecognitionProfile = AppRecognitionProfile.Conversational,
                    Keyterms = null
                },
                CancellationToken.None);

        Assert.Equal("Die Postleitzahl ist ungueltig.", replayBuffer.LastSpokenOutput);
    }
}
