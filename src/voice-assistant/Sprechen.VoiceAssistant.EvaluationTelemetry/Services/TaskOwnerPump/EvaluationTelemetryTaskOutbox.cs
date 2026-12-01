using Microsoft.Extensions.Logging;
using Sprechen.Mda.Contracts.V1.Telemetry;

namespace Sprechen.VoiceAssistant.EvaluationTelemetry;

/// <summary>
/// Versendet die Ereignisse eines exklusiv gesperrten Durchlaufs bis zur Bestätigung
/// und lokalen Bereinigung. Warte- und Netzwerkaufrufe halten die interne Zustandssperre nicht.
/// </summary>
internal sealed partial class EvaluationTelemetryTaskOutbox
{
    private void StartTaskOwner(EvaluationTelemetryTaskOwner owner)
    {
        if (owner.TryStartPump())
        {
            _ = RunTaskOwnerAsync(owner);
        }
    }

    private async Task RunTaskOwnerAsync(EvaluationTelemetryTaskOwner owner)
    {
        Exception? completionFailure = null;
        try
        {
            while (!_shutdown.IsCancellationRequested)
            {
                var work = _state.TakeNextTaskWork(owner, CanRestoreIdentity);
                if (work.AppendedTerminalEvent is not null)
                {
                    LogEnqueued(work.AppendedTerminalEvent);
                }

                if (work.Acceptance is not null)
                {
                    owner.TerminalAcceptance.TrySetResult(work.Acceptance);
                }

                if (work.CleanupCommitted)
                {
                    if (await TryClearCommittedAsync(owner).ConfigureAwait(false))
                    {
                        return;
                    }

                    continue;
                }

                if (work.CheckpointSignal is not null)
                {
                    await work.CheckpointSignal.WaitAsync(_shutdown.Token).ConfigureAwait(false);
                    continue;
                }

                if (work.PendingEvent is not { } pendingEvent)
                {
                    completionFailure = work.Failure;
                    return;
                }

                var result = await DeliverAsync(pendingEvent).ConfigureAwait(false);
                if (result.Status == EvaluationTelemetryDeliveryStatus.TransientFailure)
                {
                    await _infrastructure.RetryDelay.WaitAsync(
                        pendingEvent.DeliveryAttempts,
                        result.RetryAfter,
                        _shutdown.Token).ConfigureAwait(false);
                    continue;
                }

                if (!_state.TryApplyDeliveryOutcome(
                        owner,
                        pendingEvent,
                        result,
                        CanRestoreIdentity,
                        _infrastructure.Logger,
                        out var terminalEvent,
                        out var deliveryFailure))
                {
                    completionFailure = deliveryFailure;
                    return;
                }

                if (terminalEvent is not null)
                {
                    LogEnqueued(terminalEvent);
                }
            }
        }
        catch (OperationCanceledException) when (_shutdown.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            completionFailure = exception;
            _infrastructure.Logger.LogError(
                exception,
                "Evaluation identity owner {LeaseKey} stopped; its persisted events remain quarantined.",
                owner.LeaseKey);
        }
        finally
        {
            await CompleteTaskOwnerAsync(owner, completionFailure).ConfigureAwait(false);
        }
    }

    private async Task CompleteTaskOwnerAsync(
        EvaluationTelemetryTaskOwner owner,
        Exception? completionFailure)
    {
        try
        {
            await owner.Lease.DisposeAsync().ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            completionFailure ??= exception;
        }

        _state.UnregisterTaskOwner(owner);

        if (owner.CheckpointCleared)
        {
            // A release exception cannot undo the durable commit.
            owner.LocalCommit.TrySetResult();
        }
        else if (completionFailure is not null)
        {
            owner.TerminalAcceptance.TrySetException(completionFailure);
            owner.LocalCommit.TrySetException(completionFailure);
        }
    }

    private async Task<bool> TryClearCommittedAsync(EvaluationTelemetryTaskOwner owner)
    {
        try
        {
            _state.ClearCommittedCheckpoint(owner);
            return true;
        }
        catch (Exception exception) when (exception is IOException or InvalidOperationException)
        {
            _infrastructure.Logger.LogWarning(
                exception,
                "Committed evaluation checkpoint {StorageKey} could not be cleared; cleanup will retry under the identity lease.",
                owner.StorageKey);
            await _infrastructure.RetryDelay.WaitAsync(1, retryAfter: null, cancellationToken: _shutdown.Token).ConfigureAwait(false);
            return false;
        }
    }


    private async Task<EvaluationTelemetryDeliveryResult> DeliverAsync(EvaluationTelemetryStoredEvent pendingEvent)
    {
        try
        {
            return await _infrastructure.Transport.DeliverAsync(pendingEvent.Body, _shutdown.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (_shutdown.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            _infrastructure.Logger.LogWarning(
                exception,
                "Evaluation delivery attempt for {EventId} failed before an acknowledgement.",
                pendingEvent.EventId);
            return new EvaluationTelemetryDeliveryResult(EvaluationTelemetryDeliveryStatus.TransientFailure);
        }
    }
}
