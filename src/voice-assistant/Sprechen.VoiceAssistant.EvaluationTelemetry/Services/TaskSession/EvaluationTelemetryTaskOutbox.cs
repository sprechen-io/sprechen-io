using System.Text.Json;
using Sprechen.Mda.Contracts.V1.Telemetry;
using Sprechen.Speech.App.Contracts.Services;

namespace Sprechen.VoiceAssistant.EvaluationTelemetry;

/// <summary>
/// Bindet Aufgabenbeginn, Abschlusswunsch und lokalen Abschluss an dieselbe
/// Identitätssperre und den zugehörigen dauerhaften Empfangsbeleg.
/// </summary>
internal sealed partial class EvaluationTelemetryTaskOutbox
{
    internal async Task<EvaluationSession> StartTaskAsync(
        EvaluationSession proposedSession,
        EvaluationTelemetryEnvelopeIdentity identity,
        object? taskStartPayload,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(proposedSession);
        ArgumentNullException.ThrowIfNull(identity);

        if (!ShouldCaptureCurrentRun(identity))
        {
            _state.SuppressTask(proposedSession.SessionId);

            return proposedSession;
        }

        await EnsureInitializedAsync().WaitAsync(cancellationToken).ConfigureAwait(false);

        if (!ShouldCaptureCurrentRun(identity))
        {
            throw new InvalidOperationException("The task capture context changed during initialization.");
        }

        var leaseKey = EvaluationTelemetryOutboxKeys.BuildIdentityLeaseKey(identity);
        var adopted = _state.TryAdoptRegisteredTerminal(leaseKey, proposedSession, identity, CanRestoreIdentity);
        if (adopted is not null)
        {
            return adopted;
        }

        var lease = await _infrastructure.ExclusiveLease.TryAcquireAsync(leaseKey, cancellationToken).ConfigureAwait(false);
        if (lease is null)
        {
            throw new EvaluationSessionAlreadyActiveException();
        }

        var retainLease = false;
        try
        {
            _state.EnsureTaskOwnerReleased(leaseKey);
            if (!ShouldCaptureCurrentRun(identity))
            {
                throw new InvalidOperationException("The task capture context changed while acquiring its lease.");
            }

            EvaluationTelemetryOutboxCheckpoint? restoredCheckpoint;
            try
            {
                restoredCheckpoint = LoadIdentityCheckpoint(identity);
            }
            catch (Exception exception) when (exception is JsonException or NotSupportedException)
            {
                var quarantineFailure = _state.QuarantineIdentity(leaseKey, exception);
                throw quarantineFailure;
            }
            if (restoredCheckpoint is not null)
            {
                if (restoredCheckpoint.Phase == EvaluationTelemetryOutboxPhases.Faulted)
                {
                    throw new EvaluationTelemetryDeliveryRejectedException(restoredCheckpoint.PermanentFailureStatusCode);
                }

                restoredCheckpoint = CloseRestoredActiveCheckpointAsAbandoned(restoredCheckpoint);
                var restoredOwner = _state.RegisterTaskOwner(
                    leaseKey,
                    restoredCheckpoint,
                    lease,
                    restoredTerminalAdoptionAvailable: true);
                retainLease = true;
                if (restoredCheckpoint.Phase != EvaluationTelemetryOutboxPhases.Committed)
                {
                    StartTaskOwner(restoredOwner);
                }

                return _state.AdoptRestoredTerminal(proposedSession, restoredOwner, restoredCheckpoint);
            }

            var checkpoint = _eventFactory.CreateTaskCheckpoint(proposedSession.SessionId, identity, taskStartPayload);
            _state.SaveCheckpoint(checkpoint);

            LogEnqueued(checkpoint.PendingEvents[0]);
            var owner = _state.RegisterTaskOwner(
                leaseKey,
                checkpoint,
                lease,
                restoredTerminalAdoptionAvailable: false);
            retainLease = true;
            StartTaskOwner(owner);
            return proposedSession;
        }
        finally
        {
            if (!retainLease)
            {
                await lease.DisposeAsync().ConfigureAwait(false);
            }
        }
    }

    internal async Task<EvaluationSessionAcceptance?> RequestTaskEndAsync(
        EvaluationSession session,
        EvaluationTelemetryEnvelopeIdentity identity,
        TelemetryTaskEndOutcome outcome,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(identity);
        ArgumentNullException.ThrowIfNull(outcome);

        var (owner, terminalEvent) = _state.BeginTaskEnd(session, identity, outcome, CanRestoreIdentity);
        if (owner is null)
        {
            return null;
        }

        if (terminalEvent is not null)
        {
            LogEnqueued(terminalEvent);
        }

        _state.SignalCheckpoint(owner.StorageKey);
        return await owner.TerminalAcceptance.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
    }

    internal async Task CommitTaskAsync(
        EvaluationSessionAcceptance acceptance,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(acceptance);
        cancellationToken.ThrowIfCancellationRequested();

        var (owner, resumeCommittedOwner) = _state.CommitAcceptedTask(acceptance);
        if (resumeCommittedOwner)
        {
            StartTaskOwner(owner);
        }

        _state.SignalCheckpoint(owner.StorageKey);
        await owner.LocalCommit.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
    }
}
