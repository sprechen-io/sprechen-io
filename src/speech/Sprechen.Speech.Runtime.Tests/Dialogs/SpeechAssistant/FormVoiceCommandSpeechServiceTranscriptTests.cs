using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using AppRecognitionProfile = Sprechen.Speech.App.Contracts.Services.RecognitionProfile;
using AppSpeechTranscript = Sprechen.Speech.App.Contracts.Services.SpeechTranscript;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandSpeechServiceFixture;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandSpeechServiceTestCollection))]
public sealed class FormVoiceCommandSpeechServiceTranscriptTests
{
    [Fact]
    public async Task CaptureTranscriptAsync_WhenConfidenceProvided_UsesConfidencePercentFromProto()
    {
        var messageBus = new SynchronousClientMessageBus();
        var utterance = CreateUtterance();

        var speechClient = new Mock<ISpeechInputClient>(MockBehavior.Strict);
        speechClient
            .Setup(s => s.SpeechToTextAsync(utterance, "de", It.IsAny<Sprechen.Speech.App.Contracts.Services.RecognitionProfile>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AppSpeechTranscript("hallo", 64));

        var textToSpeechPlayer = new Mock<ITextToSpeechPlayer>(MockBehavior.Strict);
        textToSpeechPlayer
            .Setup(t => t.SpeakAsync("Bitte sprechen", "de", 1.25d, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var recordingService = CreateListeningRecorder(utterance);

        var service = CreateService(
            messageBus,
            speechClient.Object,
            textToSpeechPlayer.Object,
            recordingService.Object);

        var listeningStarted = false;

        var result = await service.CaptureTranscriptAsync(
            "Bitte sprechen",
            "de",
            CreateCaptureSettings(new VoiceDialogSettings { AllowBargeIn = false, SpeechRate = 1.25d }),
            () => listeningStarted = true,
            telemetryContext: null,
            AppRecognitionProfile.Conversational,
            keyterms: null,
            CancellationToken.None);

        Assert.True(listeningStarted);
        Assert.Equal("hallo", result.Transcript);
        Assert.Equal(64, result.SttConfidencePercent);
        speechClient.VerifyAll();
        textToSpeechPlayer.VerifyAll();
        recordingService.VerifyAll();
    }

    [Fact]
    public async Task CaptureTranscriptAsync_WhenConfidenceIsMissing_ReturnsNullPercent()
    {
        var messageBus = new SynchronousClientMessageBus();
        var utterance = CreateUtterance();

        var speechClient = new Mock<ISpeechInputClient>(MockBehavior.Strict);
        speechClient
            .Setup(s => s.SpeechToTextAsync(utterance, "de", It.IsAny<Sprechen.Speech.App.Contracts.Services.RecognitionProfile>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AppSpeechTranscript("hallo", null));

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

        Assert.Equal("hallo", result.Transcript);
        Assert.Null(result.SttConfidencePercent);
        speechClient.VerifyAll();
        textToSpeechPlayer.VerifyAll();
        recordingService.VerifyAll();
    }

    [Fact]
    public async Task CaptureTranscriptAsync_WhenRecognitionReturnsEmptyTranscript_ReturnsNoTranscriptResult()
    {
        var messageBus = new SynchronousClientMessageBus();
        var utterance = CreateUtterance();

        var speechClient = new Mock<ISpeechInputClient>(MockBehavior.Strict);
        speechClient
            .Setup(s => s.SpeechToTextAsync(utterance, "de", It.IsAny<Sprechen.Speech.App.Contracts.Services.RecognitionProfile>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AppSpeechTranscript(string.Empty, 12));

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
        Assert.Equal(12, result.SttConfidencePercent);
        Assert.Null(result.FailureCode);
        Assert.Null(result.Recoverable);
        speechClient.VerifyAll();
        textToSpeechPlayer.VerifyAll();
        recordingService.VerifyAll();
    }
}
