using System.Text.Json;
using Microsoft.Extensions.Logging;
using Sprechen.Mda.Contracts.V1.Telemetry;

using EvaluationTelemetryImpl = Sprechen.VoiceAssistant.EvaluationTelemetry.EvaluationTelemetry;

using static Sprechen.VoiceAssistant.Dialogs.Tests.Telemetry.EvaluationTelemetryOutboxEnvelope;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Telemetry.EvaluationTelemetryTaskOutboxFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Telemetry;

[Collection(CollectionName)]
public sealed class EvaluationTelemetryTaskOutboxDeliveryTests
{
    [Fact]
    public async Task TransientTaskEndFailure_RetriesByteIdenticalBodyAndCompletesOnlyAfter204()
    {
        var store = new InMemoryEvaluationTelemetryOutboxStore();
        var transport = new RecordingEvaluationTelemetryDeliveryTransport();
        transport.Enqueue(Accepted());
        transport.Enqueue(new EvaluationTelemetryDeliveryResult(EvaluationTelemetryDeliveryStatus.TransientFailure, 503));
        transport.Enqueue(Accepted());
        var outbox = CreateOutbox(store, transport);
        var session = await StartTaskAsync(outbox);

        var acceptance = Assert.IsType<EvaluationSessionAcceptance>(
            await outbox.RequestTaskEndAsync(session, Identity(), SuccessfulOutcome(), CancellationToken.None));

        Assert.Equal(3, transport.Bodies.Count);
        Assert.Equal(transport.Bodies[1], transport.Bodies[2]);
        Assert.Equal(TelemetryEventNames.TaskEnd, ReadString(transport.Bodies[1], TelemetryEnvelopeFieldNames.Event));
        var acceptedCheckpoint = Assert.Single(store.Checkpoints.Values);
        Assert.Contains("\"phase\":\"accepted\"", acceptedCheckpoint, StringComparison.Ordinal);
        Assert.Contains(acceptance.EventId, acceptedCheckpoint, StringComparison.Ordinal);
        Assert.Contains(acceptance.BodySha256, acceptedCheckpoint, StringComparison.Ordinal);

        await outbox.CommitTaskAsync(acceptance, CancellationToken.None);
        await WaitUntilAsync(() => store.Checkpoints.Count == 0);
    }

    [Fact]
    public async Task UnexpectedTaskEndRetryFailure_FaultsAcceptanceAfterLeaseReleaseAndRetainsCheckpoint()
    {
        var timeout = TimeSpan.FromSeconds(15);
        var retryAfter = TimeSpan.FromSeconds(3);
        var failure = new InvalidOperationException("The task retry delay failed unexpectedly.");
        var retryDelay = new GatedTaskRetryDelay();
        var store = new InMemoryEvaluationTelemetryOutboxStore();
        var lease = new GatedEvaluationTelemetryLease(failRelease: false);
        var logger = new CapturingLogger<EvaluationTelemetryImpl>();
        var transport = new RecordingEvaluationTelemetryDeliveryTransport();
        transport.Enqueue(Accepted());
        transport.Enqueue(new EvaluationTelemetryDeliveryResult(EvaluationTelemetryDeliveryStatus.TransientFailure, 503, retryAfter));
        using var outbox = CreateOutbox(store, transport, lease, retryDelay, logger);
        var session = await StartTaskAsync(outbox).WaitAsync(timeout);
        var end = outbox.RequestTaskEndAsync(session, Identity(), SuccessfulOutcome(), CancellationToken.None);

        KeyValuePair<string, string> checkpoint;
        try
        {
            var retry = await retryDelay.Started.WaitAsync(timeout);
            Assert.Equal(1, retry.Attempt);
            Assert.Equal(retryAfter, retry.RetryAfter);
            checkpoint = Assert.Single(store.Checkpoints);
            retryDelay.Fail(failure);

            await lease.ReleaseStarted.WaitAsync(timeout);
            Assert.Equal(1, lease.HeldCount);
            Assert.False(end.IsCompleted);
        }
        finally
        {
            retryDelay.Cancel();
            lease.FinishRelease();
        }

        var observed = await Assert.ThrowsAsync<InvalidOperationException>(() => end.WaitAsync(timeout));
        Assert.Same(failure, observed);
        Assert.Equal(0, lease.HeldCount);
        Assert.Equal(checkpoint, Assert.Single(store.Checkpoints));

        Assert.Equal(2, transport.Bodies.Count);
        var terminalBody = transport.Bodies[1];
        Assert.Equal(TelemetryEventNames.TaskEnd, ReadString(terminalBody, TelemetryEnvelopeFieldNames.Event));
        using var persisted = JsonDocument.Parse(checkpoint.Value);
        var pending = Assert.Single(persisted.RootElement.GetProperty("pending_events").EnumerateArray());
        Assert.Equal(terminalBody, pending.GetProperty("body").GetString());
        Assert.Equal(EvaluationTelemetryOutboxPhases.Ending, persisted.RootElement.GetProperty("phase").GetString());

        var error = Assert.Single(logger.Entries, entry => entry.Level == LogLevel.Error);
        Assert.Equal(EvaluationTelemetryOutboxKeys.BuildIdentityLeaseKey(Identity()), error.Values["LeaseKey"]);
        Assert.Equal(
            "Evaluation identity owner {LeaseKey} stopped; its persisted events remain quarantined.",
            error.Values["{OriginalFormat}"]);
    }

    [Fact]
    public async Task TaskEnd_IsDeferredUntilPredecessorsAreAcknowledged_AndCountsAcknowledgedKeys()
    {
        var store = new InMemoryEvaluationTelemetryOutboxStore();
        var transport = new BlockingPredecessorEvaluationTelemetryDeliveryTransport();
        var outbox = CreateOutbox(store, transport);
        var session = await StartTaskAsync(outbox);
        var attachment = EvaluationTelemetryTransitionAttacher.Attach(
            TelemetryEventNames.FocusChange,
            new Dictionary<string, object?>
            {
                [TelemetryPayloadProperties.FieldId] = "field-1",
            });

        outbox.EnqueueTaskEvent(
            session,
            Identity(),
            TelemetryEventNames.FocusChange,
            attachment.Payload,
            attachment.Transitions);
        await transport.PredecessorObserved;
        var endTask = outbox.RequestTaskEndAsync(
            session,
            Identity(),
            SuccessfulOutcome(),
            CancellationToken.None);

        Assert.False(endTask.IsCompleted);
        Assert.DoesNotContain(
            transport.Bodies,
            body => ReadString(body, TelemetryEnvelopeFieldNames.Event) == TelemetryEventNames.TaskEnd);

        transport.AcceptPredecessor();
        _ = Assert.IsType<EvaluationSessionAcceptance>(await endTask);

        // Der Fokusübergang steht im zugehörigen Ereignis; task_end trägt keinen Schrittzähler.
        var focusBody = transport.Bodies.Single(
            body => ReadString(body, TelemetryEnvelopeFieldNames.Event) == TelemetryEventNames.FocusChange);
        using var focusDocument = JsonDocument.Parse(focusBody);
        Assert.Single(
            focusDocument.RootElement
                .GetProperty(TelemetryEnvelopeFieldNames.Data)
                .GetProperty(TelemetryPayloadProperties.CanonicalTransitions)
                .EnumerateArray());
    }

    [Fact]
    public async Task PermanentTerminalFailure_FaultsEndAndKeepsTheCheckpointQuarantined()
    {
        var store = new InMemoryEvaluationTelemetryOutboxStore();
        var transport = new RecordingEvaluationTelemetryDeliveryTransport();
        transport.Enqueue(Accepted());
        transport.Enqueue(new EvaluationTelemetryDeliveryResult(EvaluationTelemetryDeliveryStatus.PermanentFailure, 422));
        var outbox = CreateOutbox(store, transport);
        var session = await StartTaskAsync(outbox);

        var exception = await Assert.ThrowsAsync<EvaluationTelemetryDeliveryRejectedException>(
            () => outbox.RequestTaskEndAsync(session, Identity(), SuccessfulOutcome(), CancellationToken.None));

        Assert.Equal(422, exception.StatusCode);
        Assert.Contains("\"phase\":\"faulted\"", Assert.Single(store.Checkpoints.Values), StringComparison.Ordinal);
    }

    private sealed class GatedTaskRetryDelay : IEvaluationTelemetryRetryDelay
    {
        private readonly TaskCompletionSource<(int Attempt, TimeSpan? RetryAfter)> _started =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _completion = new(TaskCreationOptions.RunContinuationsAsynchronously);

        internal Task<(int Attempt, TimeSpan? RetryAfter)> Started => _started.Task;

        internal void Fail(Exception failure) => _completion.SetException(failure);

        internal void Cancel() => _completion.TrySetCanceled();

        public Task WaitAsync(int attempt, TimeSpan? retryAfter, CancellationToken cancellationToken)
        {
            _started.TrySetResult((attempt, retryAfter));
            return _completion.Task.WaitAsync(cancellationToken);
        }
    }
}
