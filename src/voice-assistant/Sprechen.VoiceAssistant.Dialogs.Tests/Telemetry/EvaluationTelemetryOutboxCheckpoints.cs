using System.Text.Json.Nodes;

using static Sprechen.VoiceAssistant.Dialogs.Tests.Telemetry.EvaluationTelemetryOutboxEventData;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Telemetry.EvaluationTelemetryTaskOutboxFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Telemetry;

internal static class EvaluationTelemetryOutboxCheckpoints
{
    internal static async Task<InMemoryEvaluationTelemetryOutboxStore> CreatePersistedActiveCheckpointAsync()
    {
        var store = new InMemoryEvaluationTelemetryOutboxStore();
        var transport = new RecordingEvaluationTelemetryDeliveryTransport();
        var outbox = CreateOutbox(store, transport);
        _ = await StartTaskAndWaitForAcknowledgementAsync(outbox, store);
        outbox.Dispose();
        return store;
    }

    internal static async Task<InMemoryEvaluationTelemetryOutboxStore> CreatePersistedFocusCheckpointAsync()
    {
        var store = new InMemoryEvaluationTelemetryOutboxStore();
        using var outbox = CreateOutbox(store, new RecordingEvaluationTelemetryDeliveryTransport());
        var session = await StartTaskAndWaitForAcknowledgementAsync(outbox, store);

        var focusAcknowledged = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        store.CheckpointWritten += ObserveAcknowledgement;
        try
        {
            EnqueueFocusChange(outbox, session, Identity());
            await focusAcknowledged.Task.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.Equal(2, AcknowledgedEventCount(store));
            return store;
        }
        finally
        {
            store.CheckpointWritten -= ObserveAcknowledgement;
        }

        void ObserveAcknowledgement(string checkpoint)
        {
            if (CountAcknowledgedEvents(checkpoint) == 2)
            {
                focusAcknowledged.TrySetResult();
            }
        }
    }

    internal static async Task<InMemoryEvaluationTelemetryOutboxStore>
        CreatePersistedDetailedStatusBatchCheckpointAsync()
    {
        var store = new InMemoryEvaluationTelemetryOutboxStore();
        var outbox = CreateOutbox(store, new RecordingEvaluationTelemetryDeliveryTransport());
        var session = await StartTaskAndWaitForAcknowledgementAsync(outbox, store);

        EnqueueFocusChange(outbox, session, Identity());
        await WaitUntilAsync(() => AcknowledgedEventCount(store) == 2);

        var batch = new[]
        {
            CreateFieldCompletionInput("field-1", completed: true),
            CreateFieldCompletionInput("field-2", completed: true),
        };
        outbox.EnqueueTaskEvents(session, Identity(), batch);
        await WaitUntilAsync(() => AcknowledgedEventCount(store) == 4);
        outbox.Dispose();
        return store;
    }

    internal static async Task<InMemoryEvaluationTelemetryOutboxStore>
        CreatePersistedCompletionBaselineCheckpointAsync()
    {
        var store = new InMemoryEvaluationTelemetryOutboxStore();
        var outbox = CreateOutbox(store, new RecordingEvaluationTelemetryDeliveryTransport());
        var session = await StartTaskAndWaitForAcknowledgementAsync(outbox, store);
        outbox.PrimeTaskCompletionAdoption(session, Identity(), CreateIncompleteCompletionBaseline("field-1"));
        outbox.Dispose();
        return store;
    }

    internal static async Task<InMemoryEvaluationTelemetryOutboxStore> CreatePersistedEndingCheckpointAsync()
    {
        var store = new InMemoryEvaluationTelemetryOutboxStore();
        var transport = new BlockingTerminalEvaluationTelemetryDeliveryTransport();
        var outbox = CreateOutbox(store, transport);
        var session = await StartTaskAsync(outbox);
        _ = outbox.RequestTaskEndAsync(session, Identity(), SuccessfulOutcome(), CancellationToken.None);
        await transport.TerminalObserved;
        outbox.Dispose();
        return store;
    }

    internal static async Task<InMemoryEvaluationTelemetryOutboxStore> CreatePersistedAcceptedCheckpointAsync()
    {
        var store = new InMemoryEvaluationTelemetryOutboxStore();
        var outbox = CreateOutbox(store, new RecordingEvaluationTelemetryDeliveryTransport());
        var session = await StartTaskAsync(outbox);
        _ = Assert.IsType<EvaluationSessionAcceptance>(
            await outbox.RequestTaskEndAsync(session, Identity(), SuccessfulOutcome(), CancellationToken.None));
        outbox.Dispose();
        return store;
    }

    internal static int AcknowledgedEventCount(InMemoryEvaluationTelemetryOutboxStore store)
        => CountAcknowledgedEvents(Assert.Single(store.Checkpoints.Values));

    private static int CountAcknowledgedEvents(string serializedCheckpoint)
    {
        var checkpoint = JsonNode.Parse(serializedCheckpoint)!.AsObject();
        return checkpoint["acknowledged_events"]!.AsArray().Count;
    }

    internal static async Task<EvaluationSession> StartTaskAndWaitForAcknowledgementAsync(
        EvaluationTelemetryTaskOutbox outbox,
        InMemoryEvaluationTelemetryOutboxStore store)
    {
        var session = await StartTaskAsync(outbox);
        await WaitUntilAsync(() => AcknowledgedEventCount(store) == 1);
        return session;
    }

    internal static async Task<InMemoryEvaluationTelemetryOutboxStore> CreateHistoricalCheckpointAsync(
        string phase, EvaluationTelemetryEnvelopeIdentity identity)
    {
        var store = new InMemoryEvaluationTelemetryOutboxStore();
        var transport = new RecordingEvaluationTelemetryDeliveryTransport();
        var retry = new BlockingEvaluationTelemetryRetryDelay();
        var outbox = CreateOutbox(store, transport, retryDelay: retry);
        var session = await StartTaskAsync(outbox, Session() with { FormId = identity.TaskId }, identity);
        await WaitUntilAsync(() => AcknowledgedEventCount(store) == 1);
        if (phase == "active")
        {
            transport.Enqueue(new EvaluationTelemetryDeliveryResult(EvaluationTelemetryDeliveryStatus.TransientFailure, 503));
            EnqueueFocusChange(outbox, session, identity);
            await retry.WaitObserved.WaitAsync(TimeSpan.FromSeconds(5));
            outbox.Dispose();
            return store;
        }
        if (phase is "ending" or "faulted")
        {
            transport.Enqueue(new EvaluationTelemetryDeliveryResult(
                phase == "ending" ? EvaluationTelemetryDeliveryStatus.TransientFailure : EvaluationTelemetryDeliveryStatus.PermanentFailure,
                phase == "ending" ? 503 : 422));
        }
        var end = outbox.RequestTaskEndAsync(session, identity, SuccessfulOutcome(), CancellationToken.None);
        if (phase == "ending")
        {
            await retry.WaitObserved.WaitAsync(TimeSpan.FromSeconds(5));
            outbox.Dispose();
            await Assert.ThrowsAsync<ObjectDisposedException>(() => end);
            return store;
        }
        if (phase == "faulted")
        {
            await Assert.ThrowsAsync<EvaluationTelemetryDeliveryRejectedException>(() => end);
            outbox.Dispose();
            return store;
        }
        var acceptance = Assert.IsType<EvaluationSessionAcceptance>(await end);
        if (phase == "committed")
        {
            store.DeleteFailuresRemaining = 1;
            var commit = outbox.CommitTaskAsync(acceptance, CancellationToken.None);
            await retry.WaitObserved.WaitAsync(TimeSpan.FromSeconds(5));
            outbox.Dispose();
            await Assert.ThrowsAsync<ObjectDisposedException>(() => commit);
        }
        else
        {
            outbox.Dispose();
        }
        return store;
    }

    internal static JsonObject ReadTransitionAdoption(JsonObject checkpoint)
        => checkpoint["transition_adoption_state"]!.AsObject();
}
