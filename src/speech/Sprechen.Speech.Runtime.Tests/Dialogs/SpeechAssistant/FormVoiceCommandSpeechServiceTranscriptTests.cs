using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using AppSpeechTranscript = Sprechen.Speech.App.Contracts.Services.SpeechTranscript;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandSpeechServiceFixture;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandSpeechServiceTestCollection))]
public sealed class FormVoiceCommandSpeechServiceTranscriptTests
{
    [Fact]
    public async Task CaptureTranscriptAsync_WhenConfidenceProvided_UsesConfidencePercentFromProto()
    {
        var utterance = CreateUtterance();

        var speechClient = new Mock<ISpeechInputClient>(MockBehavior.Strict);
        SetupRecognition(speechClient, utterance)
            .ReturnsAsync(new AppSpeechTranscript("hallo", 64));

        var textToSpeechPlayer = new Mock<ITextToSpeechPlayer>(MockBehavior.Strict);
        textToSpeechPlayer
            .Setup(t => t.SpeakAsync(CapturePrompt, CaptureLanguage, 1.25d, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var recordingService = CreateListeningRecorder(utterance);

        var service = CreateCaptureService(speechClient.Object, textToSpeechPlayer.Object, recordingService.Object);

        var listeningStarted = false;

        var result = await CapturePromptAsync(
            service,
            CreateCaptureSettings(new VoiceDialogSettings { AllowBargeIn = false, SpeechRate = 1.25d }),
            () => listeningStarted = true);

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
        var utterance = CreateUtterance();

        var speechClient = new Mock<ISpeechInputClient>(MockBehavior.Strict);
        SetupRecognition(speechClient, utterance)
            .ReturnsAsync(new AppSpeechTranscript("hallo", null));

        var textToSpeechPlayer = CreateCompletedPromptPlayer(CapturePrompt, CaptureLanguage);

        var recordingService = CreateListeningRecorder(utterance);

        var service = CreateCaptureService(speechClient.Object, textToSpeechPlayer.Object, recordingService.Object);

        var result = await CapturePromptAsync(
            service,
            CreateCaptureSettings(new VoiceDialogSettings { AllowBargeIn = false }));

        Assert.Equal("hallo", result.Transcript);
        Assert.Null(result.SttConfidencePercent);
        speechClient.VerifyAll();
        textToSpeechPlayer.VerifyAll();
        recordingService.VerifyAll();
    }

    [Fact]
    public async Task CaptureTranscriptAsync_WhenRecognitionReturnsEmptyTranscript_ReturnsNoTranscriptResult()
    {
        var utterance = CreateUtterance();

        var speechClient = new Mock<ISpeechInputClient>(MockBehavior.Strict);
        SetupRecognition(speechClient, utterance)
            .ReturnsAsync(new AppSpeechTranscript(string.Empty, 12));

        var textToSpeechPlayer = CreateCompletedPromptPlayer(CapturePrompt, CaptureLanguage);

        var recordingService = CreateListeningRecorder(utterance);

        var service = CreateCaptureService(speechClient.Object, textToSpeechPlayer.Object, recordingService.Object);

        var result = await CapturePromptAsync(
            service,
            CreateCaptureSettings(new VoiceDialogSettings { AllowBargeIn = false }));

        Assert.Null(result.Transcript);
        Assert.Equal(12, result.SttConfidencePercent);
        Assert.Null(result.FailureCode);
        Assert.Null(result.Recoverable);
        speechClient.VerifyAll();
        textToSpeechPlayer.VerifyAll();
        recordingService.VerifyAll();
    }
}
