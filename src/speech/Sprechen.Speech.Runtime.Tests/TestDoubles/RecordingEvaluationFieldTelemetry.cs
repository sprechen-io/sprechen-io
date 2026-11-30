using System.Collections.Concurrent;
using Sprechen.Speech.App.Contracts.Evaluation;

namespace Sprechen.Speech.Runtime.Tests.TestDoubles;

internal abstract class RecordingEvaluationFieldTelemetry : IEvaluationFieldTelemetry
{
    private readonly IEvaluationFieldTelemetry _inner;

    // Alle Telemetrierollen einer Instanz schreiben in dieselbe Queue.
    private readonly ConcurrentQueue<RecordedTelemetryCall> _calls = new();

    protected RecordingEvaluationFieldTelemetry(IEvaluationFieldTelemetry inner)
    {
        _inner = inner ?? throw new ArgumentNullException(nameof(inner));
    }

    public IReadOnlyList<RecordedTelemetryCall> Calls => _calls.ToArray();

    /// <summary>
    /// Die ausdrücklich aufgezeichneten Texte der Telemetrieaufrufe.
    /// In übergebenen Objekten enthaltene Texte werden nicht rekursiv erfasst.
    /// </summary>
    public IReadOnlyList<string> StringArguments => _calls
        .SelectMany(call => call.StringArguments)
        .ToArray();

    public void TrackFieldFocus(EvaluationSession session, string fieldId)
    {
        Record(nameof(TrackFieldFocus), fieldId);
        _inner.TrackFieldFocus(session, fieldId);
    }

    public void TrackFieldAttempt(EvaluationSession session, string fieldId, string inputMode, bool success, int? sttConfidencePercent = null)
    {
        Record(nameof(TrackFieldAttempt), fieldId, inputMode, success.ToString());
        _inner.TrackFieldAttempt(session, fieldId, inputMode, success, sttConfidencePercent);
    }

    public void TrackNoSpeechDetected(EvaluationSession session, string fieldId)
    {
        Record(nameof(TrackNoSpeechDetected), fieldId);
        _inner.TrackNoSpeechDetected(session, fieldId);
    }

    public void TrackConstraintViolation(
        EvaluationSession session,
        string fieldId,
        string errorCode,
        string severity,
        string trigger)
    {
        Record(nameof(TrackConstraintViolation), fieldId, errorCode, severity, trigger);
        _inner.TrackConstraintViolation(session, fieldId, errorCode, severity, trigger);
    }

    public void TrackConstraintViolation(
        EvaluationSession session,
        string fieldId,
        string errorCode,
        string severity,
        string scope,
        string? fieldGroupId,
        string trigger)
    {
        Record(nameof(TrackConstraintViolation), fieldId, errorCode, severity, scope, fieldGroupId, trigger);
        _inner.TrackConstraintViolation(session, fieldId, errorCode, severity, scope, fieldGroupId, trigger);
    }

    public void TrackRepairAttempt(EvaluationSession session, string fieldId, string repairMode)
    {
        Record(nameof(TrackRepairAttempt), fieldId, repairMode);
        _inner.TrackRepairAttempt(session, fieldId, repairMode);
    }

    public void TrackInputModeChanged(EvaluationSession session, string fieldId, string fromMode, string toMode, string trigger)
    {
        Record(nameof(TrackInputModeChanged), fieldId, fromMode, toMode, trigger);
        _inner.TrackInputModeChanged(session, fieldId, fromMode, toMode, trigger);
    }

    protected void Record(string method, params string?[] arguments)
        => _calls.Enqueue(new RecordedTelemetryCall(
            method,
            arguments.Where(argument => argument is not null).Select(argument => argument!).ToArray()));
}
