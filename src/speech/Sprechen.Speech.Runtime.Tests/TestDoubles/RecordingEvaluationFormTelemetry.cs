using Sprechen.Speech.App.Contracts.Evaluation;

namespace Sprechen.Speech.Runtime.Tests.TestDoubles;

internal abstract class RecordingEvaluationFormTelemetry
    : RecordingEvaluationFieldTelemetry, IEvaluationFormTelemetry
{
    private readonly IEvaluationFormStatusTelemetry _inner;

    protected RecordingEvaluationFormTelemetry(IEvaluationFormTelemetry inner)
        : base(inner)
    {
        _inner = inner;
    }

    public void TrackNavigationError(EvaluationSession session, string errorCode, string scope)
    {
        Record(nameof(TrackNavigationError), errorCode, scope);
        _inner.TrackNavigationError(session, errorCode, scope);
    }

    public void TrackNavigationAidNoTarget(EvaluationSession session, string commandId)
    {
        Record(nameof(TrackNavigationAidNoTarget), commandId);
        _inner.TrackNavigationAidNoTarget(session, commandId);
    }

    public void TrackStatusSnapshot(EvaluationSession session, EvaluationFormStatusSnapshot snapshot)
    {
        Record(nameof(TrackStatusSnapshot));
        _inner.TrackStatusSnapshot(session, snapshot);
    }

    public void TrackFieldAndGroupStatus(EvaluationSession session, EvaluationDetailedFormStatus snapshot)
    {
        Record(nameof(TrackFieldAndGroupStatus));
        _inner.TrackFieldAndGroupStatus(session, snapshot);
    }
}
