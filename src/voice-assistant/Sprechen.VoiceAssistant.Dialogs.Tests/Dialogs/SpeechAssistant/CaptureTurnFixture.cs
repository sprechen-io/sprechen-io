using Moq;
using Moq.Language.Flow;
using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

/// <summary>
/// Gemeinsamer Testaufbau für die Erfassung eines Feldwerts mit Fehlerbehandlung und Kontext.
/// Wiederholungs- und Telemetrietests verwenden dadurch dieselbe Zusammenstellung der Dienste.
/// </summary>
internal static class CaptureTurnFixture
{
    private const string FieldId = "date_of_birth";
    private const string FieldLabel = "Geburtsdatum";

    internal static (
        FormVoiceCommandFieldTranscriptCapture Capture,
        RecordingSpeechService RecordingSpeech,
        FormVoiceCommandSpokenOutputReplayBuffer Buffer,
        FormFieldSnapshot Field,
        FormVoiceCommandFieldTurnContext TurnContext) Create(
        IFormVoiceCommandSpeechService captureSpeech,
        IEvaluationTelemetry? evaluationTelemetry = null,
        EvaluationSession? evaluationSession = null)
    {
        var telemetry = evaluationTelemetry ?? Mock.Of<IEvaluationTelemetry>();
        var recordingSpeech = new RecordingSpeechService();
        var buffer = new FormVoiceCommandSpokenOutputReplayBuffer();
        var errorHandling = new FormVoiceCommandFieldErrorHandlingService(
            telemetry, recordingSpeech, buffer, new CaptureReplayPolicy());
        var capture = new FormVoiceCommandFieldTranscriptCapture(captureSpeech, errorHandling);

        var context = CaptureFieldFormFixture.CreateContext(FieldId, FieldLabel);
        var field = CaptureFieldFormFixture.CreateFieldSnapshot(FieldId, FieldLabel);
        var session = evaluationSession
            ?? new EvaluationSession("session-routing", EvaluationChannel.Voice, "app", "app/form");
        var stateTracker = new FormVoiceCommandStateTracker(telemetry, session);
        stateTracker.BeginFieldPrompt(field.FieldGroupId);
        var autoHelp = new FormVoiceCommandAutoHelpTracker(
            new VoiceDialogSettings { MaxRetries = 0 },
            Mock.Of<IFormVoiceCommandPromptService>(),
            stateTracker,
            Mock.Of<IFormDialogRuntime>(),
            isoCode: "de");

        var turnContext = new FormVoiceCommandFieldTurnContext(
            context,
            Mock.Of<IFormDialogRuntime>(),
            field,
            session,
            stateTracker,
            new FormVoiceCommandFieldFeedback(autoHelp, new FormVoiceCommandUnrecognizedInputEscalationPolicy()),
            Mock.Of<IFormDialogPrivacyReadbackPolicy>());

        return (capture, recordingSpeech, buffer, field, turnContext);
    }

    internal static ISetup<IFormVoiceCommandSpeechService, Task<SpeechCaptureResult>> SetupVoiceCapture(
        Mock<IFormVoiceCommandSpeechService> speech)
        => speech.Setup(s => s.CaptureTranscriptAsync(
            It.IsAny<string>(),
            "de",
            It.IsAny<FormVoiceCommandCaptureSettings>(),
            It.IsAny<Action>(),
            It.IsAny<SpeechCaptureTelemetryContext?>(),
            It.IsAny<RecognitionProfile>(),
            It.IsAny<SpeechKeyterms?>(),
            It.IsAny<CancellationToken>()));
}
