using Moq;
using Moq.Language.Flow;
using Sprechen.Mda.Contracts.V1.Catalog;
using AppRecognitionProfile = Sprechen.Speech.App.Contracts.Services.RecognitionProfile;
using AppSpeechTranscript = Sprechen.Speech.App.Contracts.Services.SpeechTranscript;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[CollectionDefinition(nameof(FormVoiceCommandSpeechServiceTestCollection))]
public sealed class FormVoiceCommandSpeechServiceTestCollection
{
}

internal static class FormVoiceCommandSpeechServiceFixture
{
    internal const string CapturePrompt = "Bitte sprechen";
    internal const string CaptureLanguage = "de";

    internal static IFormVoiceCommandSpeechService CreateCaptureService(
        ISpeechRecognitionClient speechRecognitionClient,
        ITextToSpeechPlayer textToSpeechPlayer,
        IFormVoiceCommandRecordingService recordingService,
        IFormVoiceCommandSpokenOutputReplayBuffer? replayBuffer = null)
        => CreateService(
            new SynchronousClientMessageBus(),
            speechRecognitionClient,
            textToSpeechPlayer,
            recordingService,
            replayBuffer: replayBuffer);

    internal static IFormVoiceCommandSpeechService CreateService(
        IClientMessageBus messageBus,
        ISpeechRecognitionClient speechRecognitionClient,
        ITextToSpeechPlayer textToSpeechPlayer,
        IFormVoiceCommandRecordingService recordingService,
        IEvaluationTelemetry? telemetry = null,
        FormVoiceCommandNoInputFeedbackObserver? noInputFeedback = null,
        IFormVoiceCommandSpokenOutputReplayBuffer? replayBuffer = null)
    {
        ArgumentNullException.ThrowIfNull(messageBus);
        ArgumentNullException.ThrowIfNull(speechRecognitionClient);
        ArgumentNullException.ThrowIfNull(textToSpeechPlayer);
        ArgumentNullException.ThrowIfNull(recordingService);

        var signals = SpeechInteractionSignalsTestFactory.Create(messageBus);
        return FormVoiceCommandSpeechServiceTestFactory.Create(
            telemetry ?? Mock.Of<IEvaluationTelemetry>(),
            signals,
            new SpeechRecognitionWorker(speechRecognitionClient),
            textToSpeechPlayer,
            recordingService,
            noInputFeedback,
            replayBuffer);
    }

    internal static FormVoiceCommandCaptureSettings CreateCaptureSettings(
        VoiceDialogSettings voiceSettings,
        int pauseAfterPromptMs = 0)
        => new(
            voiceSettings,
            pauseAfterPromptMs,
            SpeechCapturePromptPresentation.Spoken,
            SpeechInputAcceptanceFeedback.Standard);

    internal static CapturedSpeechAudio CreateUtterance()
        => CreateUtterance([0x1]);

    internal static CapturedSpeechAudio CreateUtterance(byte[] chunk)
        => new(SpeechAudioMimeType.Pcm, [chunk]);

    internal static (
        IFormVoiceCommandSpeechService Service,
        Mock<ISpeechInputClient> SpeechClient,
        Mock<ITextToSpeechPlayer> TextToSpeechPlayer,
        Mock<IFormVoiceCommandRecordingService> RecordingService) ArrangeCompletedPromptCapture(
        Action<ISetup<ISpeechInputClient, Task<AppSpeechTranscript>>> configureRecognition,
        double? expectedSpeechRate = null)
    {
        var utterance = CreateUtterance();
        var speechClient = new Mock<ISpeechInputClient>(MockBehavior.Strict);
        configureRecognition(SetupRecognition(speechClient, utterance));

        Mock<ITextToSpeechPlayer> textToSpeechPlayer;
        if (expectedSpeechRate is { } speechRate)
        {
            textToSpeechPlayer = new Mock<ITextToSpeechPlayer>(MockBehavior.Strict);
            textToSpeechPlayer
                .Setup(t => t.SpeakAsync(CapturePrompt, CaptureLanguage, speechRate, It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);
        }
        else
        {
            textToSpeechPlayer = CreateCompletedPromptPlayer(CapturePrompt, CaptureLanguage);
        }

        var recordingService = CreateListeningRecorder(utterance);
        var service = CreateCaptureService(speechClient.Object, textToSpeechPlayer.Object, recordingService.Object);
        return (service, speechClient, textToSpeechPlayer, recordingService);
    }

    internal static ISetup<ISpeechInputClient, Task<AppSpeechTranscript>> SetupRecognition(
        Mock<ISpeechInputClient> client,
        CapturedSpeechAudio utterance)
        => client.Setup(s => s.SpeechToTextAsync(
            utterance,
            CaptureLanguage,
            It.IsAny<AppRecognitionProfile>(),
            It.IsAny<CancellationToken>()));

    internal static Task<SpeechCaptureResult> CapturePromptAsync(
        IFormVoiceCommandSpeechService service,
        FormVoiceCommandCaptureSettings captureSettings,
        Action? onStartListening = null,
        CancellationToken cancellationToken = default)
        => service.CaptureTranscriptAsync(
                new FormValueCaptureRequest
                {
                    Prompt = CapturePrompt,
                    IsoCode = CaptureLanguage,
                    CaptureSettings = captureSettings,
                    OnStartListening = onStartListening ?? (static () => { }),
                    TelemetryContext = null,
                    RecognitionProfile = AppRecognitionProfile.Conversational,
                    Keyterms = null
                },
                cancellationToken);

    internal static Mock<ITextToSpeechPlayer> CreateCompletedPromptPlayer()
    {
        var player = new Mock<ITextToSpeechPlayer>(MockBehavior.Strict);
        player
            .Setup(t => t.SpeakAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<double>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        return player;
    }

    internal static Mock<ITextToSpeechPlayer> CreateCompletedPromptPlayer(string prompt, string language)
        => CreatePromptPlayer(prompt, language, static () => Task.CompletedTask);

    internal static Mock<ITextToSpeechPlayer> CreatePromptPlayer(string prompt, string language, Func<Task> playPrompt)
    {
        var player = new Mock<ITextToSpeechPlayer>(MockBehavior.Strict);
        player
            .Setup(t => t.SpeakAsync(prompt, language, It.IsAny<double>(), It.IsAny<CancellationToken>()))
            .Returns(playPrompt);
        return player;
    }

    internal static Mock<IFormVoiceCommandRecordingService> CreateListeningRecorder(CapturedSpeechAudio utterance)
    {
        var recordingService = new Mock<IFormVoiceCommandRecordingService>(MockBehavior.Strict);
        SetupListeningRecording(recordingService).ReturnsAsync(utterance);
        return recordingService;
    }

    internal static ISetup<IFormVoiceCommandRecordingService, Task<CapturedSpeechAudio>> SetupListeningRecording(
        Mock<IFormVoiceCommandRecordingService> recordingService)
        => recordingService.Setup(r => r.RecordUntilSpeechAsync(
            SpeechCaptureMode.Listening,
            It.IsAny<VoiceDialogSettings>(),
            It.IsAny<SampleCursor?>(),
            It.IsAny<CancellationToken>()));

    internal static IFormVoiceCommandSpeechService CreateScriptedService(
        IClientMessageBus messageBus,
        ScriptedSpeechInputClient speechClient,
        ITextToSpeechPlayer textToSpeechPlayer,
        IFormVoiceCommandAttemptObserver? attemptObserver = null)
    {
        var recordingService = new FormVoiceCommandRecordingService(speechClient, speechClient, attemptObserver);
        return CreateService(messageBus, speechClient, textToSpeechPlayer, recordingService);
    }

    internal static IFormVoiceCommandSpeechService CreateNoInputService(
        IClientMessageBus messageBus,
        ScriptedSpeechInputClient speechClient,
        ITextToSpeechPlayer textToSpeechPlayer)
    {
        var noInputFeedback = new FormVoiceCommandNoInputFeedbackObserver(textToSpeechPlayer);
        var recordingService = new FormVoiceCommandRecordingService(speechClient, speechClient, noInputFeedback);
        return CreateService(messageBus, speechClient, textToSpeechPlayer, recordingService, noInputFeedback: noInputFeedback);
    }
}
