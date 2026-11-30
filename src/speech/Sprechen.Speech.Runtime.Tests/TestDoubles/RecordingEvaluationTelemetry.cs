using Sprechen.Speech.App.Contracts.Evaluation;

namespace Sprechen.Speech.Runtime.Tests.TestDoubles;

/// <summary>
/// Leitet Telemetrieaufrufe weiter und sammelt ausgewählte Argumente als Text.
/// Workflowtests können diese Aufzeichnungen auf unerwünschten Klartext prüfen.
/// </summary>
internal sealed class RecordingEvaluationTelemetry : RecordingEvaluationFormTelemetry, IEvaluationTelemetry
{
    private readonly IEvaluationTelemetry _inner;

    public RecordingEvaluationTelemetry(IEvaluationTelemetry inner)
        : base(inner)
    {
        _inner = inner;
    }

    public async Task<EvaluationSession> StartSessionAsync(
        string applicationId,
        string formId,
        string requestedLanguage,
        EvaluationChannel channel,
        CancellationToken cancellationToken)
    {
        Record(nameof(StartSessionAsync), applicationId, formId, requestedLanguage);
        return await _inner.StartSessionAsync(
            applicationId,
            formId,
            requestedLanguage,
            channel,
            cancellationToken);
    }

    public async Task<EvaluationSessionAcceptance?> EndSessionAsync(
        EvaluationSession session,
        EvaluationOutcome outcome,
        EvaluationTaskCompletion completion,
        CancellationToken cancellationToken)
    {
        Record(nameof(EndSessionAsync), outcome.ToString());
        return await _inner.EndSessionAsync(session, outcome, completion, cancellationToken);
    }

    public Task CommitSessionAsync(EvaluationSessionAcceptance acceptance, CancellationToken cancellationToken)
        => _inner.CommitSessionAsync(acceptance, cancellationToken);

    public void TrackStateEntry(EvaluationSession session, string state)
    {
        Record(nameof(TrackStateEntry), state);
        _inner.TrackStateEntry(session, state);
    }

    public void TrackBargeIn(EvaluationSession session, string? interruptedPromptId = null)
    {
        Record(nameof(TrackBargeIn), interruptedPromptId);
        _inner.TrackBargeIn(session, interruptedPromptId);
    }

    public void TrackNoSpeechDetected()
    {
        Record(nameof(TrackNoSpeechDetected));
        _inner.TrackNoSpeechDetected();
    }

    public void TrackGlobalCommand(EvaluationSession session, string commandId)
    {
        Record(nameof(TrackGlobalCommand), commandId);
        _inner.TrackGlobalCommand(session, commandId);
    }

    public void TrackCommandRecognitionFailure(EvaluationSession session, string failureReason, string? commandId)
    {
        Record(nameof(TrackCommandRecognitionFailure), failureReason, commandId);
        _inner.TrackCommandRecognitionFailure(session, failureReason, commandId);
    }

    public void TrackDestructiveCommandResolved(EvaluationSession session, string commandId, bool confirmed, bool refractoryBlocked = false)
    {
        Record(nameof(TrackDestructiveCommandResolved), commandId, confirmed.ToString(), refractoryBlocked.ToString());
        _inner.TrackDestructiveCommandResolved(session, commandId, confirmed, refractoryBlocked);
    }

    public void TrackAmbiguityResolved(
        EvaluationSession session,
        string ambiguityType,
        string resolutionStrategy,
        string signalClass,
        string result,
        string? fieldId,
        string? commandId)
    {
        Record(nameof(TrackAmbiguityResolved), ambiguityType, resolutionStrategy, signalClass, result, fieldId, commandId);
        _inner.TrackAmbiguityResolved(session, ambiguityType, resolutionStrategy, signalClass, result, fieldId, commandId);
    }
}
