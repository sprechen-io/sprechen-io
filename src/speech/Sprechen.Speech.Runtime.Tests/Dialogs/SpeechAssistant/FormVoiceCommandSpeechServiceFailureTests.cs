using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using AppRecognitionProfile = Sprechen.Speech.App.Contracts.Services.RecognitionProfile;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandSpeechServiceFixture;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandSpeechServiceTestCollection))]
public sealed class FormVoiceCommandSpeechServiceFailureTests
{
    [Fact]
    public async Task CaptureTranscriptAsync_WhenSpeechToTextFails_ReturnsRecoverableFailureCode()
    {
        // Nach erschöpften Erkennungswiederholungen muss das Ergebnis STT_BACKOFF_EXHAUSTED als behebbaren Fehler enthalten.
        var messageBus = new SynchronousClientMessageBus();
        var utterance = CreateUtterance();

        var speechClient = new Mock<ISpeechInputClient>(MockBehavior.Strict);
        speechClient
            .Setup(s => s.SpeechToTextAsync(utterance, "de", It.IsAny<Sprechen.Speech.App.Contracts.Services.RecognitionProfile>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("stt failed"));

        var textToSpeechPlayer = CreateCompletedPromptPlayer("Bitte sprechen", "de");

        var recordingService = CreateListeningRecorder(utterance);

        var service = CreateService(
            messageBus,
            speechClient.Object,
            textToSpeechPlayer.Object,
            recordingService.Object);

        var result = await service.CaptureTranscriptAsync(
            "Bitte sprechen",
            "de",
            CreateCaptureSettings(new VoiceDialogSettings { AllowBargeIn = false }),
            onStartListening: static () => { },
            telemetryContext: null,
            AppRecognitionProfile.Conversational,
            keyterms: null,
            CancellationToken.None);

        Assert.Null(result.Transcript);
        Assert.Equal(SpeechRecognitionBackoffExhaustedException.CodeValue, result.FailureCode);
        Assert.True(result.Recoverable);
        textToSpeechPlayer.VerifyAll();
        recordingService.VerifyAll();
    }

    [Fact]
    public async Task CaptureTranscriptAsync_WhenPromptPlaybackFails_Rethrows()
    {
        var messageBus = new SynchronousClientMessageBus();
        var speechClient = new Mock<ISpeechInputClient>(MockBehavior.Strict);

        var textToSpeechPlayer = new Mock<ITextToSpeechPlayer>(MockBehavior.Strict);
        textToSpeechPlayer
            .Setup(t => t.SpeakAsync("Bitte sprechen", "de", It.IsAny<double>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("tts failed"));

        var recordingService = new Mock<IFormVoiceCommandRecordingService>(MockBehavior.Strict);

        var service = CreateService(
            messageBus,
            speechClient.Object,
            textToSpeechPlayer.Object,
            recordingService.Object);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => service.CaptureTranscriptAsync(
            "Bitte sprechen",
            "de",
            CreateCaptureSettings(new VoiceDialogSettings { AllowBargeIn = false }),
            onStartListening: static () => { },
            telemetryContext: null,
            AppRecognitionProfile.Conversational,
            keyterms: null,
            CancellationToken.None));

        Assert.Contains("tts failed", exception.Message, StringComparison.Ordinal);
        speechClient.VerifyNoOtherCalls();
        textToSpeechPlayer.VerifyAll();
        recordingService.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ConfirmYesNoAsync_WhenAnswerUnrecognized_RaisesAttemptObserverCarryingUnrecognizedAnswerFailure()
    {
        var messageBus = new SynchronousClientMessageBus();
        var speechClient = new ScriptedSpeechInputClient();
        var utterance = CreateUtterance();
        await speechClient.Script.EnqueueRecordStepAsync(_ => Task.FromResult(utterance));
        await speechClient.Script.EnqueueRecordStepAsync(_ => Task.FromResult(utterance));
        speechClient.Script.EnqueueTranscript("blubberdiblub", 70);
        speechClient.Script.EnqueueTranscript(YesNo.GetYesWord("de"), 95);

        var attempts = new List<FormVoiceCommandAttempt>();
        var observer = new Mock<IFormVoiceCommandAttemptObserver>();
        observer
            .Setup(o => o.OnAttemptStartingAsync(It.IsAny<FormVoiceCommandAttempt>(), It.IsAny<CancellationToken>()))
            .Callback<FormVoiceCommandAttempt, CancellationToken>((attempt, _) => attempts.Add(attempt))
            .Returns(Task.CompletedTask);

        var textToSpeechPlayer = CreateCompletedPromptPlayer();

        var service = CreateScriptedService(messageBus, speechClient, textToSpeechPlayer.Object, observer.Object);

        var result = await service.ConfirmYesNoAsync(
            CreateCaptureSettings(new VoiceDialogSettings { AllowBargeIn = false, MaxRetries = 2, NoInputTimeoutMs = 500 }),
            "Bitte bestaetigen",
            "de",
            telemetryContext: null,
            CancellationToken.None);

        Assert.Equal<bool?>(true, result);
        Assert.Equal(
            [
                new FormVoiceCommandAttempt(1, 3, FormVoiceCommandAttemptFailure.None),
                new FormVoiceCommandAttempt(2, 3, FormVoiceCommandAttemptFailure.UnrecognizedAnswer),
            ],
            attempts);
    }

    [Fact]
    public async Task ConfirmYesNoAsync_WhenCapturedTranscriptIsBlank_RaisesAttemptObserverWithUnrecognizedAnswerNotNoInput()
    {
        var messageBus = new SynchronousClientMessageBus();
        var speechClient = new ScriptedSpeechInputClient();
        var utterance = CreateUtterance();
        await speechClient.Script.EnqueueRecordStepAsync(_ => Task.FromResult(utterance));
        await speechClient.Script.EnqueueRecordStepAsync(_ => Task.FromResult(utterance));

        // Aufgenommenes Audio ohne Erkennungstext ist UnrecognizedAnswer, kein Ablauf der Anfangsstillefrist.
        speechClient.Script.EnqueueTranscript(string.Empty, 12);
        speechClient.Script.EnqueueTranscript(YesNo.GetYesWord("de"), 95);

        var attempts = new List<FormVoiceCommandAttempt>();
        var observer = new Mock<IFormVoiceCommandAttemptObserver>();
        observer
            .Setup(o => o.OnAttemptStartingAsync(It.IsAny<FormVoiceCommandAttempt>(), It.IsAny<CancellationToken>()))
            .Callback<FormVoiceCommandAttempt, CancellationToken>((attempt, _) => attempts.Add(attempt))
            .Returns(Task.CompletedTask);

        var textToSpeechPlayer = CreateCompletedPromptPlayer();

        var service = CreateScriptedService(messageBus, speechClient, textToSpeechPlayer.Object, observer.Object);

        var result = await service.ConfirmYesNoAsync(
            CreateCaptureSettings(new VoiceDialogSettings { AllowBargeIn = false, MaxRetries = 2, NoInputTimeoutMs = 500 }),
            "Bitte bestaetigen",
            "de",
            telemetryContext: null,
            CancellationToken.None);

        Assert.Equal<bool?>(true, result);
        Assert.Equal(
            [
                new FormVoiceCommandAttempt(1, 3, FormVoiceCommandAttemptFailure.None),
                new FormVoiceCommandAttempt(2, 3, FormVoiceCommandAttemptFailure.UnrecognizedAnswer),
            ],
            attempts);
    }
}
