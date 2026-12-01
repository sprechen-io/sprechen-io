using Sprechen.Mda.Contracts.V1.Telemetry;
using Sprechen.Speech.App.Contracts.Services;

namespace Sprechen.VoiceAssistant.EvaluationTelemetry;

internal sealed partial class EvaluationTelemetryOutboxState
{
    internal void SuppressTask(string sessionId)
    {
        lock (_gate)
        {
            _suppressedRuns.Add(sessionId);
        }
    }

    internal EvaluationSession? TryAdoptRegisteredTerminal(
        string leaseKey,
        EvaluationSession proposedSession,
        EvaluationTelemetryEnvelopeIdentity identity,
        Func<EvaluationTelemetryEnvelopeIdentity, bool> canRestoreIdentity)
    {
        lock (_gate)
        {
            ThrowIfIdentityQuarantined(leaseKey);
            if (!_taskOwners.TryGetValue(leaseKey, out var owner))
            {
                return null;
            }

            if (owner.CheckpointCleared)
            {
                throw new EvaluationSessionAlreadyActiveException();
            }

            var checkpoint = _checkpoints[owner.StorageKey];
            EnsureSessionBoundary(checkpoint, identity, canRestoreIdentity);
            return ConsumeRestoredTerminal(proposedSession, owner, checkpoint);
        }
    }

    internal void EnsureTaskOwnerReleased(string leaseKey)
    {
        lock (_gate)
        {
            if (_taskOwners.ContainsKey(leaseKey))
            {
                throw new EvaluationSessionAlreadyActiveException();
            }
        }
    }

    internal EvaluationSession AdoptRestoredTerminal(
        EvaluationSession proposedSession,
        EvaluationTelemetryTaskOwner owner,
        EvaluationTelemetryOutboxCheckpoint checkpoint)
    {
        lock (_gate)
        {
            return ConsumeRestoredTerminal(proposedSession, owner, checkpoint);
        }
    }

    private static EvaluationSession ConsumeRestoredTerminal(
        EvaluationSession proposedSession,
        EvaluationTelemetryTaskOwner owner,
        EvaluationTelemetryOutboxCheckpoint checkpoint)
    {
        if (checkpoint.Phase is EvaluationTelemetryOutboxPhases.Ending
                or EvaluationTelemetryOutboxPhases.Accepted
                or EvaluationTelemetryOutboxPhases.Committed
            && owner.TryConsumeRestoredTerminalAdoption())
        {
            return proposedSession with
            {
                SessionId = owner.SessionId,
                RestoredTerminal = new EvaluationSessionRestoredTerminal(
                    owner.TerminalAcceptance.Task,
                    checkpoint.TerminalIntent!.TerminationClassification
                        .ParseParticipantTaskTerminationClassification()),
            };
        }

        throw new EvaluationSessionAlreadyActiveException();
    }

    internal (EvaluationTelemetryTaskOwner? Owner, EvaluationTelemetryStoredEvent? TerminalEvent) BeginTaskEnd(
        EvaluationSession session,
        EvaluationTelemetryEnvelopeIdentity identity,
        TelemetryTaskEndOutcome outcome,
        Func<EvaluationTelemetryEnvelopeIdentity, bool> canRestoreIdentity)
    {
        EvaluationTelemetryStoredEvent? terminalEvent = null;
        lock (_gate)
        {
            if (_suppressedRuns.Remove(session.SessionId))
            {
                return (null, null);
            }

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
                throw new InvalidOperationException("Evaluation task completion was already requested.");
            }

            checkpoint = checkpoint with
            {
                Phase = EvaluationTelemetryOutboxPhases.Ending,
                TerminalIntent = outcome,
            };
            if (checkpoint.PendingEvents.Count == 0)
            {
                (checkpoint, terminalEvent) = _eventFactory.AppendTerminalEvent(checkpoint);
            }

            PersistUnderGate(checkpoint);
            return (owner, terminalEvent);
        }
    }

    internal (EvaluationTelemetryTaskOwner Owner, bool ResumeCommittedOwner) CommitAcceptedTask(
        EvaluationSessionAcceptance acceptance)
    {
        lock (_gate)
        {
            var owner = FindTaskOwner(acceptance.SessionId)
                ?? throw new InvalidOperationException("The accepted evaluation task no longer owns its identity lease.");
            var checkpoint = _checkpoints[owner.StorageKey];
            if (checkpoint.Phase is not (EvaluationTelemetryOutboxPhases.Accepted or EvaluationTelemetryOutboxPhases.Committed)
                || checkpoint.AcceptedReceipt is null
                || !string.Equals(checkpoint.SessionId, acceptance.SessionId, StringComparison.Ordinal)
                || !string.Equals(checkpoint.AcceptedReceipt.EventId, acceptance.EventId, StringComparison.Ordinal)
                || !string.Equals(checkpoint.AcceptedReceipt.BodySha256, acceptance.BodySha256, StringComparison.Ordinal))
            {
                throw new InvalidOperationException("The application commit does not match the durable accepted receipt.");
            }

            try
            {
                if (checkpoint.Phase == EvaluationTelemetryOutboxPhases.Accepted)
                {
                    PersistUnderGate(checkpoint with { Phase = EvaluationTelemetryOutboxPhases.Committed });
                    return (owner, false);
                }

                return (owner, true);
            }
            catch (Exception exception) when (exception is IOException or InvalidOperationException)
            {
                throw new EvaluationLocalCommitUnavailableException(exception);
            }
        }
    }

    private static void EnsureSessionBoundary(
        EvaluationTelemetryOutboxCheckpoint checkpoint,
        EvaluationTelemetryEnvelopeIdentity identity,
        Func<EvaluationTelemetryEnvelopeIdentity, bool> canRestoreIdentity)
    {
        if (checkpoint.Identity != identity || !canRestoreIdentity(identity))
        {
            throw new InvalidOperationException("Evaluation identity changed inside one outbox run.");
        }
    }
}
