using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using AppRecognitionProfile = Sprechen.Speech.App.Contracts.Services.RecognitionProfile;
using AppSpeechTranscript = Sprechen.Speech.App.Contracts.Services.SpeechTranscript;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandSpeechServiceFixture;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandSpeechServiceTestCollection))]
public sealed class FormVoiceCommandSpeechServiceTelemetryTests
{
    [Fact]
    public async Task CaptureTranscriptAsync_WhenPromptInterruptedBySpeech_TracksBargeInOnce()
    {
        var messageBus = new SynchronousClientMessageBus();
        var utterance = CreateUtterance();
        var promptCompletion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var recordingStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var session = new EvaluationSession("session-1", EvaluationChannel.Voice, "app", "app/form");

        var speechClient = new Mock<ISpeechInputClient>(MockBehavior.Strict);
        speechClient
            .Setup(s => s.SpeechToTextAsync(utterance, "de", It.IsAny<Sprechen.Speech.App.Contracts.Services.RecognitionProfile>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AppSpeechTranscript("hallo", null));

        var textToSpeechPlayer = new Mock<ITextToSpeechPlayer>(MockBehavior.Strict);
        textToSpeechPlayer
            .Setup(t => t.SpeakAsync("Bitte sprechen", "de", It.IsAny<double>(), It.IsAny<CancellationToken>()))
            .Returns(() => promptCompletion.Task);

        var recordingService = new Mock<IFormVoiceCommandRecordingService>(MockBehavior.Strict);
        recordingService
            .Setup(r => r.RecordUntilSpeechAsync(
                SpeechCaptureMode.PromptInterruption,
                It.IsAny<VoiceDialogSettings>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                recordingStarted.TrySetResult();
                _ = messageBus.Signals.PublishBargeInAsync();
                promptCompletion.TrySetCanceled();
                return utterance;
            });

        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Strict);
        telemetry
            .Setup(t => t.TrackBargeIn(session, null));

        var service = CreateService(
            messageBus,
            speechClient.Object,
            textToSpeechPlayer.Object,
            recordingService.Object,
            telemetry.Object);

        var result = await service.CaptureTranscriptAsync(
                new FormValueCaptureRequest
                {
                    Prompt = "Bitte sprechen",
                    IsoCode = "de",
                    CaptureSettings = CreateCaptureSettings(new VoiceDialogSettings { AllowBargeIn = true }),
                    OnStartListening = static () => { },
                    TelemetryContext = new SpeechCaptureTelemetryContext(session),
                    RecognitionProfile = AppRecognitionProfile.Conversational,
                    Keyterms = null
                },
                CancellationToken.None);

        await recordingStarted.Task.WaitAsync(TimeSpan.FromSeconds(1));

        Assert.Equal("hallo", result.Transcript);
        telemetry.VerifyAll();
        speechClient.VerifyAll();
        textToSpeechPlayer.VerifyAll();
        recordingService.VerifyAll();
    }
}
