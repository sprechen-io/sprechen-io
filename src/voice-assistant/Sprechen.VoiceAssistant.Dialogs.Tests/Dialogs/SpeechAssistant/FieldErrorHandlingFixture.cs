using Moq;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal sealed class FieldErrorHandlingFixture
{
    private const string FieldId = "name";
    private const string FieldLabel = "Name";

    internal FormVoiceCommandFieldErrorHandlingService Service { get; }
    internal EvaluationSession Session { get; }
    internal FormFieldSnapshot Field { get; }
    internal FormVoiceCommandStateTracker StateTracker { get; }
    internal FormVoiceCommandSpokenOutputReplayBuffer ReplayBuffer { get; }

    internal FieldErrorHandlingFixture(
        string sessionId,
        IEvaluationTelemetry telemetry,
        IFormVoiceCommandSpeechService speech)
    {
        ReplayBuffer = new FormVoiceCommandSpokenOutputReplayBuffer();
        Service = new FormVoiceCommandFieldErrorHandlingService(
            telemetry, speech, ReplayBuffer, new CaptureReplayPolicy());
        Session = new EvaluationSession(sessionId, EvaluationChannel.Voice, "app", "app/form");
        Field = CaptureFieldFormFixture.CreateFieldSnapshot(FieldId, FieldLabel);
        StateTracker = new FormVoiceCommandStateTracker(telemetry, Session);
    }

    internal static FormVoiceCommandContext CreateContext()
        => CaptureFieldFormFixture.CreateContext(FieldId, FieldLabel);

    internal void BeginListening()
    {
        StateTracker.BeginFieldPrompt(Field.FieldGroupId);
        StateTracker.BeginListening();
    }

    internal void BeginInterpretation()
    {
        BeginListening();
        StateTracker.BeginInterpretation();
    }

    internal void BeginValidation()
    {
        BeginInterpretation();
        StateTracker.BeginValidation();
    }

    internal Task<FormVoiceCommandFieldHandlingResult> HandleVoiceCaptureFailureAsync(
        string issueCode,
        FormVoiceCommandAutoHelpTracker autoHelp,
        bool autoReplayEligible = true)
        => Service.HandleCaptureFailureAsync(
            Session, Field, StateTracker, InputModes.Voice, issueCode, autoHelp, CancellationToken.None, autoReplayEligible);

    internal static FormVoiceCommandAutoHelpTracker CreateAutoHelpTracker()
    {
        var promptService = new Mock<IFormVoiceCommandPromptService>(MockBehavior.Strict);
        var interpreter = new Mock<IFormDialogRuntime>(MockBehavior.Strict);

        return new FormVoiceCommandAutoHelpTracker(
            new VoiceDialogSettings { MaxRetries = 0 },
            promptService.Object,
            new Mock<IFormVoiceCommandDialogStateTracker>().Object,
            interpreter.Object,
            isoCode: "de");
    }
}
