using Sprechen.Mda.Contracts.V1.Telemetry;

namespace Sprechen.VoiceAssistant.EvaluationTelemetry;

/// <summary>
/// Erfasst Entwicklungsdiagnostik zum Gesprächsablauf: Hilfe, Wiederholung, Aufnahmeversuche und gegebenenfalls Erkennungssicherheit.
/// Bei gebundener Teilnehmendenkennung werden diese zusätzlichen Signale nicht versendet. Sie sind keine primären Interaktionsschritte. Der flüchtige Versuchszustand wird auch ohne Versand weitergeführt.
/// </summary>
internal sealed class EvaluationConversationalPacingTelemetry(
    EvaluationTelemetryListeningAttempts listeningAttempts,
    EvaluationTelemetryEnvelopeEmitter envelopeEmitter,
    EvaluationConversationalPacingTelemetryPayloads payloads,
    IStudyTelemetryContext studyTelemetryContext)
{
    private const string ListeningState = "LISTENING";
    private const string HelpCommandId = "help";
    private const string RepeatCommandId = "repeat";

    private readonly EvaluationTelemetryEnvelopeEmitter _envelopeEmitter =
        envelopeEmitter ?? throw new ArgumentNullException(nameof(envelopeEmitter));
    private readonly EvaluationConversationalPacingTelemetryPayloads _payloads =
        payloads ?? throw new ArgumentNullException(nameof(payloads));
    private readonly EvaluationTelemetryListeningAttempts _listeningAttempts =
        listeningAttempts ?? throw new ArgumentNullException(nameof(listeningAttempts));
    private readonly IStudyTelemetryContext _studyTelemetryContext =
        studyTelemetryContext ?? throw new ArgumentNullException(nameof(studyTelemetryContext));

    public void TrackStateEntry(EvaluationSession session, string state)
    {
        ArgumentNullException.ThrowIfNull(session);

        if (!IsVoice(session)
            || !string.Equals(state, ListeningState, StringComparison.Ordinal))
        {
            return;
        }

        var attemptNumber = _listeningAttempts.RecordListeningStarted(session.SessionId);
        if (attemptNumber <= 1)
        {
            return;
        }

        Emit(
            session,
            _payloads.Create(
                TelemetryConversationalPacingSignalTypes.CaptureRetry,
                new EvaluationConversationalPacingSignalData { AttemptNumber = attemptNumber }));
    }

    public void TrackFieldAttempt(
        EvaluationSession session,
        string fieldId,
        string inputMode,
        bool success,
        int? sttConfidencePercent)
    {
        ArgumentNullException.ThrowIfNull(session);

        if (!IsVoice(session))
        {
            return;
        }

        var attemptNumber = ConsumeListeningAttempt(session);
        Emit(
            session,
            _payloads.Create(
                TelemetryConversationalPacingSignalTypes.FieldAttempt,
                new EvaluationConversationalPacingSignalData
                {
                    FieldId = fieldId,
                    InputMode = inputMode,
                    Success = success,
                    AttemptNumber = attemptNumber,
                    SttConfidencePercent = sttConfidencePercent,
                }));

        if (success)
        {
            _listeningAttempts.ResetListeningAttempts(session.SessionId);
        }
    }

    public void TrackNoSpeechDetected(EvaluationSession session, string fieldId)
    {
        ArgumentNullException.ThrowIfNull(session);

        if (!IsVoice(session))
        {
            return;
        }

        var attemptNumber = ConsumeListeningAttempt(session);
        Emit(
            session,
            _payloads.Create(
                TelemetryConversationalPacingSignalTypes.NoInput,
                new EvaluationConversationalPacingSignalData
                {
                    FieldId = fieldId,
                    AttemptNumber = attemptNumber,
                }));
    }

    public void TrackRepairAttempt(EvaluationSession session, string fieldId, string repairMode)
    {
        ArgumentNullException.ThrowIfNull(session);

        if (!IsVoice(session))
        {
            return;
        }

        Emit(
            session,
            _payloads.Create(
                TelemetryConversationalPacingSignalTypes.RepairAttempt,
                new EvaluationConversationalPacingSignalData
                {
                    FieldId = fieldId,
                    RepairMode = repairMode,
                }));
    }

    public void TrackGlobalCommand(EvaluationSession session, string commandId)
    {
        ArgumentNullException.ThrowIfNull(session);

        if (!IsVoice(session))
        {
            return;
        }

        var signalType = commandId switch
        {
            HelpCommandId => TelemetryConversationalPacingSignalTypes.HelpRequest,
            RepeatCommandId => TelemetryConversationalPacingSignalTypes.RepeatRequest,
            _ => null,
        };

        if (signalType is null)
        {
            _listeningAttempts.ResetListeningAttempts(session.SessionId);
            return;
        }

        var attemptNumber = ConsumeListeningAttempt(session);
        Emit(
            session,
            _payloads.Create(
                signalType,
                new EvaluationConversationalPacingSignalData
                {
                    CommandId = commandId,
                    AttemptNumber = attemptNumber,
                }));
    }

    public void TrackCommandRecognitionFailure(EvaluationSession session, string failureReason, string? commandId)
    {
        ArgumentNullException.ThrowIfNull(session);

        if (!IsVoice(session))
        {
            return;
        }

        var attemptNumber = ConsumeListeningAttempt(session);
        Emit(
            session,
            _payloads.Create(
                TelemetryConversationalPacingSignalTypes.CommandRecognitionFailure,
                new EvaluationConversationalPacingSignalData
                {
                    CommandId = commandId,
                    FailureReason = failureReason,
                    AttemptNumber = attemptNumber,
                }));
    }

    public void TrackBargeIn(EvaluationSession session, string fieldId, string? interruptedPromptId)
    {
        ArgumentNullException.ThrowIfNull(session);

        if (!IsVoice(session))
        {
            return;
        }

        var attemptNumber = ConsumeListeningAttempt(session);
        Emit(
            session,
            _payloads.Create(
                TelemetryConversationalPacingSignalTypes.BargeIn,
                new EvaluationConversationalPacingSignalData
                {
                    FieldId = fieldId,
                    InterruptedPromptId = interruptedPromptId,
                    AttemptNumber = attemptNumber,
                }));
    }

    private int? ConsumeListeningAttempt(EvaluationSession session)
    {
        if (_listeningAttempts.TryConsumeListeningAttempt(
                session.SessionId,
                out var attemptNumber))
        {
            return attemptNumber;
        }

        return null;
    }

    private void Emit(EvaluationSession session, object data)
    {
        if (IsStudyRun)
        {
            return;
        }

        _envelopeEmitter.Emit(session, TelemetryEventNames.ConversationalPacingSignal, data);
    }

    private bool IsStudyRun => !string.IsNullOrWhiteSpace(_studyTelemetryContext.ParticipantId);

    private static bool IsVoice(EvaluationSession session) => session.Channel == EvaluationChannel.Voice;
}
