using Sprechen.Mda.Contracts.V1.Telemetry;
using Sprechen.Speech.App.Contracts.Services;

namespace Sprechen.VoiceAssistant.EvaluationTelemetry;

/// <summary>
/// Übernimmt zusammengehörige Beobachtungen in den gespeicherten Aufgabenstand und hält
/// ihre Übergänge samt Reihenfolge für die spätere Wiederanlaufprüfung fest.
/// </summary>
internal sealed partial class EvaluationTelemetryTaskOutbox
{
    internal void EnqueueTaskEvent(
        EvaluationSession session,
        EvaluationTelemetryEnvelopeIdentity identity,
        string eventName,
        object? payload,
        IReadOnlyList<TelemetryCanonicalTransition> projectedTransitions)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(identity);
        ArgumentNullException.ThrowIfNull(projectedTransitions);
        ArgumentException.ThrowIfNullOrWhiteSpace(eventName);

        EnqueueTaskEvents(
            session,
            identity,
            [new EvaluationTelemetryTaskEventInput(
                eventName,
                payload,
                projectedTransitions)]);
    }

    internal void EnqueueTaskEvents(
        EvaluationSession session,
        EvaluationTelemetryEnvelopeIdentity identity,
        IReadOnlyList<EvaluationTelemetryTaskEventInput> inputs)
    {
        ValidateTaskEventInputs(session, identity, inputs);
        if (inputs.Count == 0)
        {
            return;
        }

        var result = _state.AppendTaskEvents(session, identity, inputs, CanRestoreIdentity);
        if (result is not { } appended)
        {
            return;
        }

        foreach (var storedEvent in appended.Events)
        {
            LogEnqueued(storedEvent);
        }

        _state.SignalCheckpoint(appended.StorageKey);
    }

    internal void PrimeTaskCompletionAdoption(
        EvaluationSession session,
        EvaluationTelemetryEnvelopeIdentity identity,
        IReadOnlyList<TelemetryCanonicalTransition> completionTransitions)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(identity);
        ArgumentNullException.ThrowIfNull(completionTransitions);
        if (completionTransitions.Count == 0)
        {
            return;
        }

        _state.PrimeTaskCompletionAdoption(session, identity, completionTransitions, CanRestoreIdentity);
    }

    private static void ValidateTaskEventInputs(
        EvaluationSession session,
        EvaluationTelemetryEnvelopeIdentity identity,
        IReadOnlyList<EvaluationTelemetryTaskEventInput> inputs)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(identity);
        ArgumentNullException.ThrowIfNull(inputs);
        foreach (var input in inputs)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(input.EventName);
            ArgumentNullException.ThrowIfNull(input.ProjectedTransitions);
        }
    }
}
