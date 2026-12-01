using Microsoft.Extensions.Logging;
using Sprechen.Mda.Contracts.V1.Telemetry;
using Sprechen.Speech.App.Contracts.Services;

namespace Sprechen.VoiceAssistant.EvaluationTelemetry;

/// <summary>
/// Entscheidet unter der lokalen Sperre über den nächsten Versandschritt
/// und speichert dessen Ergebnis, bevor der asynchrone Aufgabenablauf fortfährt.
/// </summary>
internal sealed partial class EvaluationTelemetryOutboxState
{
    internal TaskPumpWork TakeNextTaskWork(
        EvaluationTelemetryTaskOwner owner,
        Func<EvaluationTelemetryEnvelopeIdentity, bool> canRestoreIdentity)
    {
        lock (_gate)
        {
            if (!_checkpoints.TryGetValue(owner.StorageKey, out var checkpoint))
            {
                return default;
            }

            if (!canRestoreIdentity(checkpoint.Identity))
            {
                return new TaskPumpWork(Failure:
                    new InvalidOperationException("The operational lifecycle is no longer current."));
            }

            if (checkpoint.Phase == EvaluationTelemetryOutboxPhases.Faulted)
            {
                return new TaskPumpWork(Failure:
                    new EvaluationTelemetryDeliveryRejectedException(checkpoint.PermanentFailureStatusCode));
            }

            if (checkpoint.Phase == EvaluationTelemetryOutboxPhases.Committed)
            {
                return new TaskPumpWork(CleanupCommitted: true);
            }

            EvaluationSessionAcceptance? acceptance = null;
            if (checkpoint.Phase == EvaluationTelemetryOutboxPhases.Accepted)
            {
                var receipt = checkpoint.AcceptedReceipt!;
                acceptance = new EvaluationSessionAcceptance(
                    checkpoint.SessionId,
                    receipt.EventId,
                    receipt.BodySha256);
            }

            EvaluationTelemetryStoredEvent? appendedTerminalEvent = null;
            if (checkpoint.PendingEvents.Count == 0
                && checkpoint.Phase == EvaluationTelemetryOutboxPhases.Ending)
            {
                (checkpoint, appendedTerminalEvent) = _eventFactory.AppendTerminalEvent(checkpoint);
                PersistUnderGate(checkpoint);
            }

            if (checkpoint.PendingEvents.Count == 0)
            {
                return new TaskPumpWork(
                    CheckpointSignal: GetCheckpointSignal(owner.StorageKey).Task,
                    AppendedTerminalEvent: appendedTerminalEvent,
                    Acceptance: acceptance);
            }

            var pendingEvent = checkpoint.PendingEvents[0] with
            {
                DeliveryAttempts = checked(checkpoint.PendingEvents[0].DeliveryAttempts + 1),
            };
            PersistUnderGate(checkpoint with
            {
                PendingEvents = [pendingEvent, .. checkpoint.PendingEvents.Skip(1)],
            });
            return new TaskPumpWork(
                PendingEvent: pendingEvent,
                AppendedTerminalEvent: appendedTerminalEvent,
                Acceptance: acceptance);
        }
    }

    internal readonly record struct TaskPumpWork(
        EvaluationTelemetryStoredEvent? PendingEvent = null,
        Task? CheckpointSignal = null,
        EvaluationTelemetryStoredEvent? AppendedTerminalEvent = null,
        EvaluationSessionAcceptance? Acceptance = null,
        bool CleanupCommitted = false,
        Exception? Failure = null);

    internal bool TryApplyDeliveryOutcome(
        EvaluationTelemetryTaskOwner owner,
        EvaluationTelemetryStoredEvent pendingEvent,
        EvaluationTelemetryDeliveryResult result,
        Func<EvaluationTelemetryEnvelopeIdentity, bool> canRestoreIdentity,
        ILogger<EvaluationTelemetry> logger,
        out EvaluationTelemetryStoredEvent? terminalEvent,
        out Exception? completionFailure)
    {
        terminalEvent = null;
        completionFailure = null;

        lock (_gate)
        {
            var checkpoint = RequireOwnedHead(owner, pendingEvent);
            if (!canRestoreIdentity(checkpoint.Identity))
            {
                completionFailure = new InvalidOperationException("The operational lifecycle is no longer current.");
                return false;
            }
            if (result.Status == EvaluationTelemetryDeliveryStatus.PermanentFailure)
            {
                checkpoint = checkpoint with
                {
                    Phase = EvaluationTelemetryOutboxPhases.Faulted,
                    PermanentFailureStatusCode = result.StatusCode,
                };
                PersistUnderGate(checkpoint);
                completionFailure = new EvaluationTelemetryDeliveryRejectedException(result.StatusCode);
                logger.LogError(
                    "Evaluation delivery permanently rejected {EventId} with status {StatusCode}; the run remains quarantined.",
                    pendingEvent.EventId,
                    result.StatusCode);
                return false;
            }

            if (string.Equals(pendingEvent.EventName, TelemetryEventNames.TaskEnd, StringComparison.Ordinal))
            {
                var receipt = new EvaluationTelemetryAcceptedReceipt(
                    pendingEvent.EventId,
                    pendingEvent.BodySha256,
                    pendingEvent.Body);
                checkpoint = checkpoint with
                {
                    Phase = EvaluationTelemetryOutboxPhases.Accepted,
                    PendingEvents = [.. checkpoint.PendingEvents.Skip(1)],
                    AcknowledgedEvents = [.. checkpoint.AcknowledgedEvents, pendingEvent],
                    AcceptedReceipt = receipt,
                };
                PersistUnderGate(checkpoint);
                return true;
            }

            checkpoint = checkpoint with
            {
                PendingEvents = [.. checkpoint.PendingEvents.Skip(1)],
                AcknowledgedEvents = [.. checkpoint.AcknowledgedEvents, pendingEvent],
            };
            if (checkpoint.PendingEvents.Count == 0
                && checkpoint.Phase == EvaluationTelemetryOutboxPhases.Ending)
            {
                (checkpoint, terminalEvent) = _eventFactory.AppendTerminalEvent(checkpoint);
            }

            PersistUnderGate(checkpoint);
        }

        return true;
    }
}
