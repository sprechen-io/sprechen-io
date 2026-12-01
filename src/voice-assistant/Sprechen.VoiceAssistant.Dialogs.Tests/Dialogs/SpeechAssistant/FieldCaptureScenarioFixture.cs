using System.Collections.Immutable;
using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class FieldCaptureScenarioFixture
{
    private const string FieldId = "favourite_colour";
    private const string FieldLabel = "Lieblingsfarbe";

    internal static (FormVoiceCommandFieldTranscriptCapture Capture, FormVoiceCommandFieldTurnContext TurnContext) CreateCapture(
        IFormVoiceCommandSpeechService speechService,
        string valueTypeKind,
        ImmutableArray<FormChoiceOption> options,
        VoiceDialogSettings? voiceSettings = null)
    {
        var telemetry = new Mock<IEvaluationTelemetry>();
        var errorHandling = new FormVoiceCommandFieldErrorHandlingService(
            telemetry.Object,
            new RecordingSpeechService(),
            new FormVoiceCommandSpokenOutputReplayBuffer(),
            new CaptureReplayPolicy());
        var capture = new FormVoiceCommandFieldTranscriptCapture(speechService, errorHandling);
        var turnContext = CreateTurnContext(valueTypeKind, options, voiceSettings, telemetry.Object);
        return (capture, turnContext);
    }

    internal static FormVoiceCommandFieldTurnContext CreateTurnContext(
        string valueTypeKind,
        ImmutableArray<FormChoiceOption> options,
        VoiceDialogSettings? voiceSettings,
        IEvaluationTelemetry? captureTelemetry = null)
    {
        var telemetry = captureTelemetry ?? Mock.Of<IEvaluationTelemetry>();
        var session = new EvaluationSession("session-keyterms", EvaluationChannel.Voice, "app", "app/form");
        var stateTracker = new FormVoiceCommandStateTracker(telemetry, session);
        var field = CaptureFieldFormFixture.CreateFieldSnapshot(FieldId, FieldLabel, valueTypeKind, options);
        stateTracker.BeginFieldPrompt(field.FieldGroupId);

        // Beim eigenständigen Feldwechsel bleibt die automatische Hilfe vom Zustandsverlauf entkoppelt.
        var autoHelp = new FormVoiceCommandAutoHelpTracker(
            voiceSettings ?? new VoiceDialogSettings { MaxRetries = 0 },
            Mock.Of<IFormVoiceCommandPromptService>(),
            captureTelemetry is null ? Mock.Of<IFormVoiceCommandDialogStateTracker>() : stateTracker,
            Mock.Of<IFormDialogRuntime>(),
            isoCode: "de");

        return new FormVoiceCommandFieldTurnContext(
            CaptureFieldFormFixture.CreateContext(FieldId, FieldLabel, voiceSettings),
            Mock.Of<IFormDialogRuntime>(),
            field,
            session,
            stateTracker,
            new FormVoiceCommandFieldFeedback(autoHelp, new FormVoiceCommandUnrecognizedInputEscalationPolicy()),
            Mock.Of<IFormDialogPrivacyReadbackPolicy>());
    }
}
