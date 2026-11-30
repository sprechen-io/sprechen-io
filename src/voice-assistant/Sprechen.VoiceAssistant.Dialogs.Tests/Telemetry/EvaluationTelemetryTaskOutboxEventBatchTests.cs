using System.Text.Json.Nodes;
using Sprechen.Mda.Contracts.V1.Telemetry;

using static Sprechen.VoiceAssistant.Dialogs.Tests.Telemetry.EvaluationTelemetryOutboxCheckpointEditor;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Telemetry.EvaluationTelemetryOutboxCheckpoints;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Telemetry.EvaluationTelemetryOutboxEventData;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Telemetry.EvaluationTelemetryTaskOutboxFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Telemetry;

[Collection(CollectionName)]
public sealed class EvaluationTelemetryTaskOutboxEventBatchTests
{
    [Fact]
    public async Task CorruptSerializedDetailedStatusBatchBoundary_FailsClosedBeforeTransport()
    {
        var store = await CreatePersistedDetailedStatusBatchCheckpointAsync();
        var checkpoint = JsonNode.Parse(Assert.Single(store.Checkpoints.Values))!.AsObject();
        var acknowledgedEvents = checkpoint["acknowledged_events"]!.AsArray();
        var batchIndexes = acknowledgedEvents
            .Select((node, index) => new
            {
                Index = index,
                EventName = node!["event_name"]!.GetValue<string>(),
                StateVersion = node["state_version"]!.GetValue<int>(),
            })
            .Where(item => string.Equals(
                item.EventName,
                TelemetryEventNames.FieldCompletionChanged,
                StringComparison.Ordinal))
            .ToArray();
        Assert.Equal(2, batchIndexes.Length);
        Assert.Single(batchIndexes.Select(item => item.StateVersion).Distinct());

        MutateStoredEventStateVersion(
            store,
            "acknowledged_events",
            batchIndexes[1].Index,
            batchIndexes[1].StateVersion + 1);
        var transport = new RecordingEvaluationTelemetryDeliveryTransport();
        var restored = CreateOutbox(store, transport);

        await Assert.ThrowsAsync<InvalidDataException>(() => StartTaskAsync(restored));

        Assert.Empty(transport.Bodies);
    }

    [Fact]
    public async Task AdjacentDetailedStatusBatchesWithTheSameStateVersion_RestoreAsDistinctOperations()
    {
        var store = new InMemoryEvaluationTelemetryOutboxStore();
        var outbox = CreateOutbox(store, new RecordingEvaluationTelemetryDeliveryTransport());
        var session = await StartTaskAsync(outbox);
        await WaitUntilAsync(() => AcknowledgedEventCount(store) == 1);

        outbox.EnqueueTaskEvents(
            session,
            Identity(),
            [CreateFieldCompletionInput("field-1", completed: true)]);
        await WaitUntilAsync(() => AcknowledgedEventCount(store) == 2);
        outbox.EnqueueTaskEvents(
            session,
            Identity(),
            [
                CreateFieldCompletionInput("field-1", completed: true),
                CreateFieldCompletionInput("field-2", completed: true),
            ]);
        await WaitUntilAsync(() => AcknowledgedEventCount(store) == 4);

        var checkpoint = JsonNode.Parse(Assert.Single(store.Checkpoints.Values))!.AsObject();
        var eventBatches = ReadTransitionAdoption(checkpoint)["ledger_entries"]!.AsArray()
            .Select(static node => node!.AsObject())
            .Where(static entry => entry["kind"]!.GetValue<string>() == "event_batch")
            .ToArray();
        Assert.Equal(3, eventBatches.Length);
        Assert.Equal(
            eventBatches[1]["state_version"]!.GetValue<int>(),
            eventBatches[2]["state_version"]!.GetValue<int>());
        Assert.Single(eventBatches[1]["event_ids"]!.AsArray());
        Assert.Equal(2, eventBatches[2]["event_ids"]!.AsArray().Count);
        outbox.Dispose();

        var restoredTransport = new RecordingEvaluationTelemetryDeliveryTransport();
        var restored = CreateOutbox(store, restoredTransport);
        var restoredSession = await StartTaskAsync(restored, Session() with { SessionId = "restored-proposal" });

        Assert.Equal(session.SessionId, restoredSession.SessionId);
        Assert.Equal(
            ParticipantTaskTerminationClassification.SessionAbandoned,
            Assert.IsType<EvaluationSessionRestoredTerminal>(restoredSession.RestoredTerminal).TerminationClassification);
    }

    [Fact]
    public async Task SplittingOnePersistedEventBatchIntoTwoLedgerEntries_FailsClosedBeforeTransport()
    {
        var store = await CreatePersistedDetailedStatusBatchCheckpointAsync();
        var key = Assert.Single(store.Checkpoints.Keys);
        var checkpoint = JsonNode.Parse(store.Checkpoints[key])!.AsObject();
        var entries = ReadTransitionAdoption(checkpoint)["ledger_entries"]!.AsArray();
        var batchIndex = entries
            .Select((node, index) => (Entry: node!.AsObject(), Index: index))
            .Single(item => item.Entry["event_ids"]!.AsArray().Count == 2)
            .Index;
        var batch = entries[batchIndex]!.AsObject();
        var eventIds = batch["event_ids"]!.AsArray().Select(static node => node!.GetValue<string>()).ToArray();
        entries.RemoveAt(batchIndex);
        entries.Insert(batchIndex, JsonNode.Parse(batch.ToJsonString()));
        entries.Insert(batchIndex + 1, JsonNode.Parse(batch.ToJsonString()));
        entries[batchIndex]!["event_ids"] = new JsonArray(eventIds[0]);
        entries[batchIndex + 1]!["event_ids"] = new JsonArray(eventIds[1]);
        store.Write(key, checkpoint.ToJsonString());
        var transport = new RecordingEvaluationTelemetryDeliveryTransport();
        var restored = CreateOutbox(store, transport);

        await Assert.ThrowsAsync<InvalidDataException>(() => StartTaskAsync(restored));

        Assert.Empty(transport.Bodies);
    }

    [Theory]
    [InlineData("remove")]
    [InlineData("duplicate")]
    [InlineData("reorder")]
    [InlineData("unknown")]
    public async Task CorruptPersistedEventBatchMembership_FailsClosedBeforeTransport(string corruption)
    {
        var store = await CreatePersistedDetailedStatusBatchCheckpointAsync();
        var key = Assert.Single(store.Checkpoints.Keys);
        var checkpoint = JsonNode.Parse(store.Checkpoints[key])!.AsObject();
        var batch = ReadTransitionAdoption(checkpoint)["ledger_entries"]!.AsArray()
            .Select(static node => node!.AsObject())
            .Single(static entry => entry["event_ids"]!.AsArray().Count == 2);
        var eventIds = batch["event_ids"]!.AsArray();
        switch (corruption)
        {
            case "remove":
                eventIds.RemoveAt(1);
                break;
            case "duplicate":
                eventIds.Add(eventIds[0]!.GetValue<string>());
                break;
            case "reorder":
                var firstEventId = eventIds[0]!.GetValue<string>();
                var secondEventId = eventIds[1]!.GetValue<string>();
                eventIds[0] = secondEventId;
                eventIds[1] = firstEventId;
                break;
            case "unknown":
                eventIds[1] = new string('0', 32);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(corruption), corruption, "Unknown test corruption.");
        }

        store.Write(key, checkpoint.ToJsonString());
        var transport = new RecordingEvaluationTelemetryDeliveryTransport();
        var restored = CreateOutbox(store, transport);

        await Assert.ThrowsAsync<InvalidDataException>(() => StartTaskAsync(restored));

        Assert.Empty(transport.Bodies);
    }
}
