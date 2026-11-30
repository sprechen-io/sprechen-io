using Sprechen.Mda.Contracts.V1.Telemetry;
using Sprechen.Speech.App.Contracts.Services;

namespace Sprechen.VoiceAssistant.EvaluationTelemetry;

internal sealed partial class EvaluationTelemetryOutboxState
{
    internal (string StorageKey, IReadOnlyList<EvaluationTelemetryStoredEvent> Events)? AppendTaskEvents(
        EvaluationSession session,
        EvaluationTelemetryEnvelopeIdentity identity,
        IReadOnlyList<EvaluationTelemetryTaskEventInput> inputs,
        Func<EvaluationTelemetryEnvelopeIdentity, bool> canRestoreIdentity)
    {
        lock (_gate)
        {
            if (_suppressedRuns.Contains(session.SessionId))
            {
                return null;
            }

            var checkpoint = GetActiveOwnedCheckpoint(session, identity, canRestoreIdentity);
            var (updatedCheckpoint, storedEvents) = AppendTaskEventBatch(checkpoint, identity, inputs);
            PersistUnderGate(updatedCheckpoint);
            return (checkpoint.StorageKey, storedEvents);
        }
    }

    internal void PrimeTaskCompletionAdoption(
        EvaluationSession session,
        EvaluationTelemetryEnvelopeIdentity identity,
        IReadOnlyList<TelemetryCanonicalTransition> completionTransitions,
        Func<EvaluationTelemetryEnvelopeIdentity, bool> canRestoreIdentity)
    {
        lock (_gate)
        {
            if (_suppressedRuns.Contains(session.SessionId))
            {
                return;
            }

            var checkpoint = GetActiveOwnedCheckpoint(session, identity, canRestoreIdentity);
            var adoption = EvaluationTelemetryTransitionAdoptionReducer.PrimeCompletionBaseline(
                checkpoint.TransitionAdoptionState.LastStateVersion,
                checkpoint.TransitionAdoptionState.AdoptedTransitionIdentities,
                completionTransitions);
            var baselineIdentities = completionTransitions
                .Select(EvaluationTelemetryTransitionAdoptionReducer.BuildIdentity)
                .ToArray();
            PersistUnderGate(checkpoint with
            {
                TransitionAdoptionState = checkpoint.TransitionAdoptionState with
                {
                    LastStateVersion = adoption.StateVersion,
                    AdoptedTransitionIdentities = adoption.AdoptedTransitionIdentities,
                    LedgerEntries =
                    [
                        .. checkpoint.TransitionAdoptionState.LedgerEntries,
                        EvaluationTelemetryTransitionAdoptionCheckpointEntry.ForCompletionBaseline(
                            adoption.StateVersion,
                            baselineIdentities),
                    ],
                },
            });
        }
    }

    private EvaluationTelemetryOutboxCheckpoint GetActiveOwnedCheckpoint(
        EvaluationSession session,
        EvaluationTelemetryEnvelopeIdentity identity,
        Func<EvaluationTelemetryEnvelopeIdentity, bool> canRestoreIdentity)
    {
        var owner = FindTaskOwner(session.SessionId)
            ?? throw GetUnownedTaskFailure(session.SessionId);
        var checkpoint = _checkpoints[owner.StorageKey];
        EnsureSessionBoundary(checkpoint, identity, canRestoreIdentity);
        if (checkpoint.Phase == EvaluationTelemetryOutboxPhases.Faulted)
        {
            throw new EvaluationTelemetryDeliveryRejectedException(checkpoint.PermanentFailureStatusCode);
        }

        if (checkpoint.Phase != EvaluationTelemetryOutboxPhases.Active)
        {
            throw new InvalidOperationException("No evaluation event can be appended after task completion was requested.");
        }

        return checkpoint;
    }

    private Exception GetUnownedTaskFailure(string sessionId)
    {
        var unownedCheckpoint = FindTaskCheckpoint(sessionId);
        if (unownedCheckpoint?.Phase == EvaluationTelemetryOutboxPhases.Faulted)
        {
            return new EvaluationTelemetryDeliveryRejectedException(unownedCheckpoint.PermanentFailureStatusCode);
        }

        return new InvalidOperationException("The evaluation task does not own its identity lease.");
    }

    private (EvaluationTelemetryOutboxCheckpoint Checkpoint, IReadOnlyList<EvaluationTelemetryStoredEvent> Events)
        AppendTaskEventBatch(
            EvaluationTelemetryOutboxCheckpoint checkpoint,
            EvaluationTelemetryEnvelopeIdentity identity,
            IReadOnlyList<EvaluationTelemetryTaskEventInput> inputs)
    {
        var projectedTransitions = inputs
            .SelectMany(static input => input.ProjectedTransitions)
            .ToArray();
        var adoption = EvaluationTelemetryTransitionAdoptionReducer.Advance(
            checkpoint.TransitionAdoptionState.LastStateVersion,
            checkpoint.TransitionAdoptionState.AdoptedTransitionIdentities,
            projectedTransitions);
        var emittedIdentities = adoption.EmittedTransitions
            .Select(EvaluationTelemetryTransitionAdoptionReducer.BuildIdentity)
            .ToHashSet(StringComparer.Ordinal);
        var storedEvents = inputs
            .Select(input => CreateStoredTaskEvent(
                input,
                identity,
                adoption,
                emittedIdentities,
                checkpoint.SessionId))
            .ToArray();
        var updatedCheckpoint = checkpoint with
        {
            TransitionAdoptionState = checkpoint.TransitionAdoptionState with
            {
                LastStateVersion = adoption.StateVersion,
                AdoptedTransitionIdentities = adoption.AdoptedTransitionIdentities,
                LedgerEntries =
                [
                    .. checkpoint.TransitionAdoptionState.LedgerEntries,
                    EvaluationTelemetryTransitionAdoptionCheckpointEntry.ForEventBatch(
                        adoption.StateVersion,
                        storedEvents.Select(static storedEvent => storedEvent.EventId).ToArray()),
                ],
            },
            PendingEvents = [.. checkpoint.PendingEvents, .. storedEvents],
        };
        return (updatedCheckpoint, storedEvents);
    }

    private EvaluationTelemetryStoredEvent CreateStoredTaskEvent(
        EvaluationTelemetryTaskEventInput input,
        EvaluationTelemetryEnvelopeIdentity identity,
        EvaluationTelemetryTransitionAdoptionResult adoption,
        IReadOnlySet<string> emittedIdentities,
        string sessionId)
    {
        var emittedTransitions = input.ProjectedTransitions
            .Where(transition => emittedIdentities.Contains(
                EvaluationTelemetryTransitionAdoptionReducer.BuildIdentity(transition)))
            .ToArray();
        var emittedPayload = EvaluationTelemetryTransitionAttacher.ReplaceTransitions(
            input.Payload,
            emittedTransitions);
        return _eventFactory.Create(
            identity,
            input.EventName,
            adoption.StateVersion,
            emittedPayload,
            sessionId: sessionId);
    }
}
