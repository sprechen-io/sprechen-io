using Moq;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class FormVoiceCommandFieldInteractionTestTelemetry
{
    internal static EvaluationSession CreateTestSession()
        => new("test-session", EvaluationChannel.Voice, "test-app", "form-1");

    internal static (Mock<IEvaluationTelemetry> Telemetry, EvaluationSession Session) CreateSubmitCommandTelemetry()
    {
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Strict);
        var session = CreateTestSession();
        telemetry.Setup(t => t.TrackGlobalCommand(session, "submit"));
        return (telemetry, session);
    }

    internal static void SetupCapturedNameTelemetry(
        Mock<IEvaluationTelemetry> telemetry,
        EvaluationSession session,
        string inputMode)
    {
        SetupFieldEntryTelemetry(telemetry, session);
        telemetry.Setup(t => t.TrackFieldAttempt(session, "name", inputMode, true, It.IsAny<int?>()));
    }

    internal static void SetupNoCommandResolutionTelemetry(
        Mock<IEvaluationTelemetry> telemetry,
        EvaluationSession session)
        => telemetry.Setup(t => t.TrackAmbiguityResolved(
            session,
            It.IsAny<string>(),
            It.IsAny<string>(),
            CommandSignalClass.NoCommand,
            It.IsAny<string>(),
            "name",
            It.IsAny<string?>()));

    internal static void SetupClearFieldCommandTelemetry(
        Mock<IEvaluationTelemetry> telemetry,
        EvaluationSession session,
        string fieldId,
        string commandId)
    {
        SetupFieldEntryTelemetry(telemetry, session, fieldId);
        telemetry.Setup(t => t.TrackGlobalCommand(session, commandId));
        telemetry.Setup(t => t.TrackAmbiguityResolved(
            session,
            It.IsAny<string>(),
            It.IsAny<string>(),
            CommandSignalClass.Clear,
            It.IsAny<string>(),
            fieldId,
            commandId));
    }

    internal static void SetupFieldEntryTelemetry(
        Mock<IEvaluationTelemetry> telemetry,
        EvaluationSession session,
        string? fieldId = null)
    {
        telemetry.Setup(t => t.TrackStateEntry(session, It.IsAny<string>()));
        if (fieldId is null)
        {
            telemetry.Setup(t => t.TrackFieldFocus(session, It.IsAny<string>()));
        }
        else
        {
            telemetry.Setup(t => t.TrackFieldFocus(session, fieldId));
        }

        telemetry.Setup(t => t.TrackStatusSnapshot(session, It.IsAny<EvaluationFormStatusSnapshot>()));
        telemetry.Setup(t => t.TrackFieldAndGroupStatus(session, It.IsAny<EvaluationDetailedFormStatus>()));
    }
}
