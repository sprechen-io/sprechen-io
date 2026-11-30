namespace Sprechen.EvaluationTelemetry.Ingestion;

/// <summary>
/// Enthält die kanonische JSONL-Zeile mit ihrer Identität oder den
/// Fehlercode einer abgelehnten Nutzlast.
/// </summary>
internal sealed class EvaluationTelemetryEnvelopeBuildResult
{
    private readonly EvaluationTelemetryLogRecord? _logRecord;

    private EvaluationTelemetryEnvelopeBuildResult(
        string jsonLine,
        string eventId,
        string participantId,
        string taskId,
        string condition,
        EvaluationTelemetryLogRecord logRecord)
    {
        Accepted = true;
        ErrorCode = EvaluationTelemetryValidationErrorCodes.None;
        JsonLine = jsonLine;
        EventId = eventId;
        ParticipantId = participantId;
        TaskId = taskId;
        Condition = condition;
        _logRecord = logRecord;
    }

    private EvaluationTelemetryEnvelopeBuildResult(string errorCode)
    {
        ErrorCode = errorCode;
        JsonLine = string.Empty;
        EventId = string.Empty;
        ParticipantId = string.Empty;
        TaskId = string.Empty;
        Condition = string.Empty;
    }

    public bool Accepted { get; }

    /// <summary>Die ablehnende Regel, <c>telemetry.validation.none</c> bei Annahme.</summary>
    public string ErrorCode { get; }

    public string JsonLine { get; }

    public string EventId { get; }

    public string ParticipantId { get; }

    public string TaskId { get; }

    public string Condition { get; }

    public EvaluationTelemetryLogRecord LogRecord => _logRecord
        ?? throw new InvalidOperationException("A refused evaluation telemetry payload has no log record.");

    public static EvaluationTelemetryEnvelopeBuildResult Accept(
        string jsonLine,
        string eventId,
        string participantId,
        string taskId,
        string condition,
        EvaluationTelemetryLogRecord logRecord)
    {
        ArgumentNullException.ThrowIfNull(logRecord);

        return new EvaluationTelemetryEnvelopeBuildResult(
            jsonLine, eventId, participantId, taskId, condition, logRecord);
    }

    public static EvaluationTelemetryEnvelopeBuildResult Reject(string errorCode)
    {
        if (string.IsNullOrWhiteSpace(errorCode))
        {
            throw new ArgumentException("A refused telemetry payload requires an error code.", nameof(errorCode));
        }

        return new EvaluationTelemetryEnvelopeBuildResult(errorCode);
    }
}
