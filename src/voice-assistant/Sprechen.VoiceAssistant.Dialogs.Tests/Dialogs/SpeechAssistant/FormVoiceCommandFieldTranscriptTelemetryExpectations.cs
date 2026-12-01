using Moq;
using Sprechen.Mda.Contracts.V1.Telemetry;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class FormVoiceCommandFieldTranscriptTelemetryExpectations
{
    internal static void VerifyFieldRecognitionWarning(
        this Mock<IEvaluationTelemetry> telemetry,
        FormVoiceCommandFieldTurnContext turn,
        string errorCode)
        => telemetry.Verify(t => t.TrackConstraintViolation(
            turn.Session,
            turn.Field.FieldId,
            errorCode,
            SeverityLevels.Warning,
            TelemetryErrorTriggers.SystemRecognition), Times.Once);
}
