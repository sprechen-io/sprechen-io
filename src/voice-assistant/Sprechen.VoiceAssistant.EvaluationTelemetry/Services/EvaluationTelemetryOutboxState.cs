using Sprechen.Mda.Contracts.V1.Telemetry;
using Sprechen.Speech.App.Contracts.Services;

namespace Sprechen.VoiceAssistant.EvaluationTelemetry;

/// <summary>
/// Koordiniert Checkpoints, Identitätsinhaber und Aufwecksignale unter derselben lokalen Sperre.
/// </summary>
internal sealed partial class EvaluationTelemetryOutboxState
{
    private readonly object _gate = new();
    private readonly Dictionary<string, EvaluationTelemetryOutboxCheckpoint> _checkpoints = new(StringComparer.Ordinal);
    private readonly Dictionary<string, EvaluationTelemetryTaskOwner> _taskOwners = new(StringComparer.Ordinal);
    private readonly Dictionary<string, InvalidDataException> _identityQuarantineFailures = new(StringComparer.Ordinal);
    private readonly HashSet<string> _suppressedRuns = new(StringComparer.Ordinal);
    private readonly Dictionary<string, TaskCompletionSource> _checkpointSignals = new(StringComparer.Ordinal);

    private readonly EvaluationTelemetryOutboxCheckpointStorage _checkpointStorage;
    private readonly EvaluationTelemetryStoredEventFactory _eventFactory;

    internal EvaluationTelemetryOutboxState(
        EvaluationTelemetryOutboxCheckpointStorage checkpointStorage,
        EvaluationTelemetryStoredEventFactory eventFactory)
    {
        _checkpointStorage = checkpointStorage;
        _eventFactory = eventFactory;
    }

    // Initialization and outside-task pump registration share this gate.
    internal object Gate => _gate;

    internal EvaluationTelemetryTaskOwner RegisterTaskOwner(
        string leaseKey,
        EvaluationTelemetryOutboxCheckpoint checkpoint,
        IEvaluationTelemetryExclusiveLeaseHandle lease,
        bool restoredTerminalAdoptionAvailable)
    {
        var owner = new EvaluationTelemetryTaskOwner(
            leaseKey,
            checkpoint.StorageKey,
            checkpoint.SessionId,
            lease,
            restoredTerminalAdoptionAvailable);
        if (checkpoint.Phase is EvaluationTelemetryOutboxPhases.Accepted or EvaluationTelemetryOutboxPhases.Committed)
        {
            var receipt = checkpoint.AcceptedReceipt!;
            owner.TerminalAcceptance.TrySetResult(new EvaluationSessionAcceptance(
                checkpoint.SessionId,
                receipt.EventId,
                receipt.BodySha256));
        }

        lock (_gate)
        {
            if (_taskOwners.ContainsKey(leaseKey))
            {
                throw new InvalidOperationException("The evaluation identity already has a process-local owner.");
            }

            _checkpoints[checkpoint.StorageKey] = checkpoint;
            _taskOwners.Add(leaseKey, owner);
        }

        return owner;
    }

    private EvaluationTelemetryTaskOwner? FindTaskOwner(string sessionId)
    {
        return _taskOwners.Values.SingleOrDefault(
            owner => string.Equals(owner.SessionId, sessionId, StringComparison.Ordinal));
    }

    private EvaluationTelemetryOutboxCheckpoint? FindTaskCheckpoint(string sessionId)
    {
        return _checkpoints.Values.SingleOrDefault(
            checkpoint => checkpoint.IsTaskRun
                && string.Equals(checkpoint.SessionId, sessionId, StringComparison.Ordinal));
    }

    private EvaluationTelemetryOutboxCheckpoint RequireOwnedHead(
        EvaluationTelemetryTaskOwner owner,
        EvaluationTelemetryStoredEvent pendingEvent)
    {
        if (!_checkpoints.TryGetValue(owner.StorageKey, out var checkpoint)
            || checkpoint.PendingEvents.Count == 0
            || !string.Equals(checkpoint.PendingEvents[0].EventId, pendingEvent.EventId, StringComparison.Ordinal)
            || !string.Equals(checkpoint.PendingEvents[0].Body, pendingEvent.Body, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Evaluation outbox FIFO ownership was lost while delivering an event.");
        }

        return checkpoint;
    }

    internal InvalidDataException QuarantineIdentity(string leaseKey, Exception cause)
    {
        lock (_gate)
        {
            if (_identityQuarantineFailures.TryGetValue(leaseKey, out var existing))
            {
                return existing;
            }

            var failure = new InvalidDataException(
                "The durable evaluation checkpoint for this task identity is quarantined.",
                cause);
            _identityQuarantineFailures.Add(leaseKey, failure);
            return failure;
        }
    }

    private void ThrowIfIdentityQuarantined(string leaseKey)
    {
        if (_identityQuarantineFailures.TryGetValue(leaseKey, out var failure))
        {
            throw failure;
        }
    }

    // Callers hold the external lease. Reading and validation keep their original position
    // before the cache update, which uses the gate shared with the pumps.
    internal EvaluationTelemetryOutboxCheckpoint? LoadCheckpoint(string storageKey)
    {
        var checkpoint = _checkpointStorage.Read(storageKey);
        if (checkpoint is not null)
        {
            lock (_gate)
            {
                _checkpoints[storageKey] = checkpoint;
            }
        }

        return checkpoint;
    }

    internal EvaluationTelemetryOutboxCheckpoint? ReloadCheckpoint(string storageKey)
    {
        var checkpoint = LoadCheckpoint(storageKey);
        if (checkpoint is null)
        {
            lock (_gate)
            {
                _checkpoints.Remove(storageKey);
            }
        }

        return checkpoint;
    }

    internal void SaveCheckpoint(EvaluationTelemetryOutboxCheckpoint checkpoint)
    {
        lock (_gate)
        {
            PersistUnderGate(checkpoint);
        }
    }

    internal (EvaluationTelemetryOutboxCheckpoint Checkpoint, EvaluationTelemetryStoredEvent? TerminalEvent)
        AbandonRecoveredActiveCheckpoint(EvaluationTelemetryOutboxCheckpoint checkpoint)
    {
        lock (_gate)
        {
            var abandoned = checkpoint with
            {
                Phase = EvaluationTelemetryOutboxPhases.Ending,
                TerminalIntent = TelemetryTaskEndProjection.Project(
                    processSubmitted: false,
                    requiredFieldsTotal: 0,
                    requiredFieldsCompleted: 0,
                    openBlockingValidationCount: 0,
                    TelemetryTaskTerminationClassifications.SessionAbandoned),
            };
            EvaluationTelemetryStoredEvent? terminalEvent = null;
            if (abandoned.PendingEvents.Count == 0)
            {
                (abandoned, terminalEvent) = _eventFactory.AppendTerminalEvent(abandoned);
            }

            PersistUnderGate(abandoned);
            return (abandoned, terminalEvent);
        }
    }

    internal (EvaluationTelemetryOutboxCheckpoint Checkpoint, EvaluationTelemetryStoredEvent PendingEvent)
        BeginOutsideTaskDelivery(string storageKey)
    {
        lock (_gate)
        {
            var checkpoint = _checkpoints[storageKey];
            var pendingEvent = checkpoint.PendingEvents[0] with
            {
                DeliveryAttempts = checked(checkpoint.PendingEvents[0].DeliveryAttempts + 1),
            };
            checkpoint = checkpoint with { PendingEvents = [pendingEvent] };
            PersistUnderGate(checkpoint);
            return (checkpoint, pendingEvent);
        }
    }

    internal void CompleteOutsideTaskDelivery(string storageKey, EvaluationTelemetryDeliveryResult result)
    {
        lock (_gate)
        {
            var checkpoint = _checkpoints[storageKey];
            if (result.Status == EvaluationTelemetryDeliveryStatus.PermanentFailure)
            {
                PersistUnderGate(checkpoint with
                {
                    Phase = EvaluationTelemetryOutboxPhases.Faulted,
                    PermanentFailureStatusCode = result.StatusCode,
                });
                return;
            }

            _checkpointStorage.Delete(storageKey);
            _checkpoints.Remove(storageKey);
        }
    }

    private void PersistUnderGate(EvaluationTelemetryOutboxCheckpoint checkpoint)
    {
        _checkpoints[checkpoint.StorageKey] = _checkpointStorage.Write(checkpoint);
    }

    private TaskCompletionSource GetCheckpointSignal(string storageKey)
    {
        if (!_checkpointSignals.TryGetValue(storageKey, out var signal) || signal.Task.IsCompleted)
        {
            signal = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            _checkpointSignals[storageKey] = signal;
        }

        return signal;
    }

    internal void SignalCheckpoint(string storageKey)
    {
        TaskCompletionSource? signal;
        lock (_gate)
        {
            _checkpointSignals.Remove(storageKey, out signal);
        }

        signal?.TrySetResult();
    }

    internal EvaluationTelemetryTaskOwner[] SnapshotTaskOwnersAwaitingCleanup()
    {
        lock (_gate)
        {
            return [.. _taskOwners.Values.Where(static owner => !owner.CheckpointCleared)];
        }
    }

    internal void UnregisterTaskOwner(EvaluationTelemetryTaskOwner owner)
    {
        lock (_gate)
        {
            if (_taskOwners.TryGetValue(owner.LeaseKey, out var currentOwner)
                && ReferenceEquals(currentOwner, owner))
            {
                if (owner.CheckpointCleared)
                {
                    _checkpoints.Remove(owner.StorageKey);
                }

                _taskOwners.Remove(owner.LeaseKey);
            }
        }
    }

    internal void ClearCommittedCheckpoint(EvaluationTelemetryTaskOwner owner)
    {
        lock (_gate)
        {
            _checkpointStorage.Delete(owner.StorageKey);
            // Keep the accepted receipt available to commit callers until the owner releases its lease.
            owner.CheckpointCleared = true;
            _checkpointSignals.Remove(owner.StorageKey);
            _eventFactory.ForgetClientOffsetClock(owner.SessionId);
        }
    }
}
