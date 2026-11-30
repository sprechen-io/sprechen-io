using System.Text.Json.Nodes;
using Sprechen.Mda.Contracts.V1.Telemetry;

using static Sprechen.VoiceAssistant.Dialogs.Tests.Telemetry.EvaluationTelemetryOutboxCheckpoints;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Telemetry.EvaluationTelemetryOutboxEventData;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Telemetry.EvaluationTelemetryOutboxEnvelope;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Telemetry.EvaluationTelemetryTaskOutboxFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Telemetry;

[Collection(CollectionName)]
public sealed class EvaluationTelemetryTaskOutboxTransitionAdoptionTests
{
    [Theory]
    [InlineData("state_version")]
    [InlineData("adoption")]
    [InlineData("assessability")]
    public async Task CorruptRestoredDurableAdoption_FailsClosedBeforeTransport(string corruption)
    {
        var store = await CreatePersistedFocusCheckpointAsync();
        var key = Assert.Single(store.Checkpoints.Keys);
        var checkpoint = JsonNode.Parse(store.Checkpoints[key])!.AsObject();
        var transitionAdoption = ReadTransitionAdoption(checkpoint);
        switch (corruption)
        {
            case "state_version":
                transitionAdoption["last_state_version"] =
                    transitionAdoption["last_state_version"]!.GetValue<int>() + 1;
                break;
            case "adoption":
                transitionAdoption["adopted_transition_identities"] = null;
                break;
            case "assessability":
                checkpoint["step_metric_not_assessable"] = true;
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

    [Fact]
    public async Task CompletionBaseline_IsDurableAndSilent_ThenARealFlipAdvancesExactlyOnce()
    {
        var store = new InMemoryEvaluationTelemetryOutboxStore();
        var transport = new RecordingEvaluationTelemetryDeliveryTransport();
        var outbox = CreateOutbox(store, transport);
        var session = await StartTaskAsync(outbox);
        await WaitUntilAsync(() => AcknowledgedEventCount(store) == 1);
        var baseline = new[]
        {
            Assert.Single(TelemetryCanonicalTransitionProjection.ForFieldCompletionChanged("field-1", completed: false)),
            Assert.Single(TelemetryCanonicalTransitionProjection.ForFieldGroupCompletionChanged("group-1", completed: false)),
        };

        outbox.PrimeTaskCompletionAdoption(session, Identity(), baseline);

        var primedCheckpoint = JsonNode.Parse(Assert.Single(store.Checkpoints.Values))!.AsObject();
        var primedTransitionAdoption = ReadTransitionAdoption(primedCheckpoint);
        Assert.Equal(1, primedTransitionAdoption["last_state_version"]!.GetValue<int>());
        Assert.Single(transport.Bodies);
        var primedEntries = primedTransitionAdoption["ledger_entries"]!.AsArray();
        Assert.Equal(2, primedEntries.Count);
        var baselineEntry = primedEntries[1]!.AsObject();
        Assert.Equal("completion_baseline", baselineEntry["kind"]!.GetValue<string>());
        Assert.Equal(1, baselineEntry["state_version"]!.GetValue<int>());
        Assert.Empty(baselineEntry["event_ids"]!.AsArray());
        Assert.Equal(2, baselineEntry["transition_identities"]!.AsArray().Count);

        outbox.EnqueueTaskEvents(
            session,
            Identity(),
            [CreateFieldCompletionInput("field-1", completed: true)]);
        await WaitUntilAsync(() => AcknowledgedEventCount(store) == 2);

        Assert.Equal(2, ReadInt(transport.Bodies[1], TelemetryEnvelopeFieldNames.StateVersion));
        var flippedCheckpoint = JsonNode.Parse(Assert.Single(store.Checkpoints.Values))!.AsObject();
        Assert.Equal(
            2,
            ReadTransitionAdoption(flippedCheckpoint)["last_state_version"]!.GetValue<int>());
    }

    [Theory]
    [InlineData("remove")]
    [InlineData("partial")]
    [InlineData("object_id")]
    [InlineData("scope")]
    [InlineData("resulting_state")]
    [InlineData("state_version")]
    public async Task CorruptPersistedCompletionBaseline_FailsClosedBeforeTransport(string corruption)
    {
        var store = await CreatePersistedCompletionBaselineCheckpointAsync();
        var key = Assert.Single(store.Checkpoints.Keys);
        var checkpoint = JsonNode.Parse(store.Checkpoints[key])!.AsObject();
        var entries = ReadTransitionAdoption(checkpoint)["ledger_entries"]!.AsArray();
        var baselineIndex = entries
            .Select((node, index) => (Entry: node!.AsObject(), Index: index))
            .Single(static item => item.Entry["kind"]!.GetValue<string>() == "completion_baseline")
            .Index;
        var baseline = entries[baselineIndex]!.AsObject();
        switch (corruption)
        {
            case "remove":
                entries.RemoveAt(baselineIndex);
                break;
            case "partial":
                baseline["transition_identities"]!.AsArray().RemoveAt(1);
                break;
            case "object_id":
                baseline["transition_identities"]![0] =
                    "field_completion_changed\u001ffield\u001f\u001fincomplete";
                break;
            case "scope":
                baseline["transition_identities"]![0] =
                    "field_completion_changed\u001ffield_group\u001ffield-1\u001fincomplete";
                break;
            case "resulting_state":
                baseline["transition_identities"]![0] =
                    "field_completion_changed\u001ffield\u001ffield-1\u001ftargeted";
                break;
            case "state_version":
                baseline["state_version"] = baseline["state_version"]!.GetValue<int>() + 1;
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
