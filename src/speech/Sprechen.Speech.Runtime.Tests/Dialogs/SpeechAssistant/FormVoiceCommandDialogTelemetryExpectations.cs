using Moq;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class FormVoiceCommandDialogTelemetryExpectations
{
    internal static Mock<IEvaluationTelemetry> CreateVoiceSessionTelemetry(
        EvaluationSession evaluationSession,
        string applicationId,
        string formId)
    {
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Strict);
        telemetry
            .Setup(t => t.StartSessionAsync(applicationId, formId, "de", EvaluationChannel.Voice, It.IsAny<CancellationToken>()))
            .ReturnsAsync(evaluationSession);
        return telemetry;
    }

    internal static void ConfigureSubmittedSessionTelemetry(
        Mock<IEvaluationTelemetry> telemetry,
        EvaluationSession evaluationSession)
    {
        telemetry
            .Setup(t => t.EndSessionAsync(evaluationSession, EvaluationOutcome.Submitted, It.IsAny<EvaluationTaskCompletion>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateAcceptance(evaluationSession));
        ConfigureAcceptedTerminalCommit(telemetry, evaluationSession);
    }

    internal static void ConfigureFieldAndCommandTelemetry(
        Mock<IEvaluationTelemetry> telemetry,
        EvaluationSession evaluationSession)
    {
        telemetry
            .Setup(t => t.TrackFieldFocus(evaluationSession, It.IsAny<string>()));
        telemetry
            .Setup(t => t.TrackStatusSnapshot(evaluationSession, It.IsAny<EvaluationFormStatusSnapshot>()));
        telemetry
            .Setup(t => t.TrackFieldAndGroupStatus(evaluationSession, It.IsAny<EvaluationDetailedFormStatus>()));
        telemetry
            .Setup(t => t.TrackFieldAttempt(evaluationSession, It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<int?>()));
        telemetry
            .Setup(t => t.TrackConstraintViolation(evaluationSession, It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()));
        telemetry
            .Setup(t => t.TrackConstraintViolation(evaluationSession, It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<string>()));
        telemetry
            .Setup(t => t.TrackStateEntry(evaluationSession, It.IsAny<string>()));
        telemetry
            .Setup(t => t.TrackGlobalCommand(evaluationSession, It.IsAny<string>()));
    }

    internal static void ConfigureRepairTelemetry(
        Mock<IEvaluationTelemetry> telemetry,
        EvaluationSession evaluationSession)
    {
        telemetry
            .Setup(t => t.TrackRepairAttempt(evaluationSession, It.IsAny<string>(), It.IsAny<string>()));
        telemetry
            .Setup(t => t.TrackNoSpeechDetected(evaluationSession, It.IsAny<string>()));
        telemetry
            .Setup(t => t.TrackCommandRecognitionFailure(evaluationSession, It.IsAny<string>(), It.IsAny<string?>()));
    }

    internal static EvaluationSessionAcceptance CreateAcceptance(EvaluationSession session)
        => new(
            session.SessionId,
            "0123456789abcdef0123456789abcdef",
            new string('a', 64));

    internal static void ConfigureAcceptedTerminalCommit(
        Mock<IEvaluationTelemetry> telemetry,
        EvaluationSession session)
    {
        var acceptance = CreateAcceptance(session);
        telemetry
            .Setup(candidate => candidate.CommitSessionAsync(acceptance, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
    }

    internal static void ConfigureNoCommandAmbiguityTelemetry(
        Mock<IEvaluationTelemetry> telemetry,
        EvaluationSession evaluationSession)
    {
        telemetry
            .Setup(t => t.TrackAmbiguityResolved(
                evaluationSession,
                It.IsAny<string>(),
                It.IsAny<string>(),
                CommandSignalClass.NoCommand,
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string?>()));
    }

    internal static Mock<IEvaluationTelemetry> CreateSingleFieldRepairTelemetry(EvaluationSession evaluationSession)
    {
        var telemetry = CreateVoiceSessionTelemetry(evaluationSession, "one-field", "one-field");
        ConfigureSubmittedSessionTelemetry(telemetry, evaluationSession);
        ConfigureFieldAndCommandTelemetry(telemetry, evaluationSession);
        ConfigureRepairTelemetry(telemetry, evaluationSession);
        ConfigureNoCommandAmbiguityTelemetry(telemetry, evaluationSession);

        return telemetry;
    }
}
