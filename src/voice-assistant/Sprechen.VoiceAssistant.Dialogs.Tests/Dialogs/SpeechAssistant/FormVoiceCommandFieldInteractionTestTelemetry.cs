using Moq;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class FormVoiceCommandFieldInteractionTestTelemetry
{
    internal static EvaluationSession CreateTestSession()
        => new("test-session", EvaluationChannel.Voice, "test-app", "form-1");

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
