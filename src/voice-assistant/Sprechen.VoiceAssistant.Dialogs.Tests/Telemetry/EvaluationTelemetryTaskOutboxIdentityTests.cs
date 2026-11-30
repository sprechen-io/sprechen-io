using System.Text.Json;
using System.Text.Json.Nodes;
using Sprechen.Mda.Contracts.V1.Telemetry;

using static Sprechen.VoiceAssistant.Dialogs.Tests.Telemetry.EvaluationTelemetryOutboxCheckpoints;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Telemetry.EvaluationTelemetryOutboxEnvelope;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Telemetry.EvaluationTelemetryTaskOutboxFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Telemetry;

[Collection(CollectionName)]
public sealed class EvaluationTelemetryTaskOutboxIdentityTests
{
    [Theory]
    [InlineData("active")]
    [InlineData("ending")]
    [InlineData("accepted")]
    [InlineData("committed")]
    [InlineData("faulted")]
    public async Task CanonicalTaskIdentity_DoesNotAdoptOrRewriteHistoricalCheckpoint(string phase)
    {
        var oldIdentity = Identity() with { TaskId = "test-app/form-1" };
        var currentIdentity = oldIdentity with { TaskId = "form-1" };
        var store = await CreateHistoricalCheckpointAsync(phase, oldIdentity);
        var oldKey = Assert.Single(store.Checkpoints.Keys);
        var before = JsonNode.Parse(store.Checkpoints[oldKey])!.AsObject();
        Assert.Equal(phase, before["phase"]!.GetValue<string>());
        var pendingBodies = before["pending_events"]!.AsArray()
            .Select(item => item!["body"]!.GetValue<string>()).ToArray();
        var acknowledgedBodies = before["acknowledged_events"]!.AsArray()
            .Select(item => item!["body"]!.GetValue<string>()).ToArray();
        var transport = new RecordingEvaluationTelemetryDeliveryTransport();
        using var restored = CreateOutbox(store, transport, exclusiveLease: new ExclusiveEvaluationTelemetryLease());

        var current = await StartTaskAsync(
            restored, Session() with { SessionId = "current-run" }, currentIdentity);

        Assert.Equal("current-run", current.SessionId);
        Assert.Null(current.RestoredTerminal);
        if (phase is "active" or "ending")
        {
            await WaitUntilAsync(() => JsonNode.Parse(store.Checkpoints[oldKey])!["phase"]!.GetValue<string>() == "accepted");
            Assert.NotEmpty(pendingBodies);
            Assert.All(pendingBodies, body => Assert.Contains(body, transport.Bodies));
        }
        else
        {
            Assert.DoesNotContain(transport.Bodies,
                body => ReadString(body, TelemetryEnvelopeFieldNames.TaskId) == oldIdentity.TaskId);
        }

        var after = JsonNode.Parse(store.Checkpoints[oldKey])!.AsObject();
        var retainedBodies = after["pending_events"]!.AsArray()
            .Concat(after["acknowledged_events"]!.AsArray())
            .Select(item => item!["body"]!.GetValue<string>()).ToArray();
        Assert.All(pendingBodies.Concat(acknowledgedBodies), body => Assert.Contains(body, retainedBodies));
        Assert.All(acknowledgedBodies, body => Assert.DoesNotContain(body, transport.Bodies));
        Assert.All(retainedBodies,
            body => Assert.Equal(oldIdentity.TaskId, ReadString(body, TelemetryEnvelopeFieldNames.TaskId)));
        if (phase == "active")
        {
            var terminal = transport.Bodies.Single(body =>
                ReadString(body, TelemetryEnvelopeFieldNames.TaskId) == oldIdentity.TaskId &&
                ReadString(body, TelemetryEnvelopeFieldNames.Event) == TelemetryEventNames.TaskEnd);
            using var terminalDocument = JsonDocument.Parse(terminal);
            Assert.Equal(TelemetryTaskEndStates.NotSubmitted,
                terminalDocument.RootElement.GetProperty(TelemetryEnvelopeFieldNames.Data)
                    .GetProperty(TelemetryPayloadProperties.EndState).GetString());
            Assert.Equal(TelemetryTaskTerminationClassifications.SessionAbandoned,
                after["terminal_intent"]!["termination_classification"]!.GetValue<string>());
        }

        var acceptance = Assert.IsType<EvaluationSessionAcceptance>(await restored.RequestTaskEndAsync(
            current, currentIdentity, SuccessfulOutcome(), CancellationToken.None));
        await restored.CommitTaskAsync(acceptance, CancellationToken.None);

        Assert.Equal(oldKey, Assert.Single(store.Checkpoints.Keys));
        Assert.Equal(after.ToJsonString(), JsonNode.Parse(store.Checkpoints[oldKey])!.ToJsonString());
        Assert.Single(transport.Bodies, body =>
            ReadString(body, TelemetryEnvelopeFieldNames.TaskId) == currentIdentity.TaskId &&
            ReadString(body, TelemetryEnvelopeFieldNames.Event) == TelemetryEventNames.TaskStart);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CanonicalTaskIdentity_ExcludesAnotherCurrentTabIndependentlyOfHistoricalLease(bool oldTabOpen)
    {
        var store = new InMemoryEvaluationTelemetryOutboxStore();
        var lease = new ExclusiveEvaluationTelemetryLease();
        var oldIdentity = Identity() with { TaskId = "test-app/form-1" };
        var currentIdentity = oldIdentity with { TaskId = "form-1" };
        using var old = CreateOutbox(store, new RecordingEvaluationTelemetryDeliveryTransport(), exclusiveLease: lease);
        if (oldTabOpen)
        {
            await StartTaskAsync(old, Session() with { FormId = oldIdentity.TaskId }, oldIdentity);
        }
        var transport = new RecordingEvaluationTelemetryDeliveryTransport();
        using var current = CreateOutbox(store, transport, exclusiveLease: lease);
        var contenderTransport = new RecordingEvaluationTelemetryDeliveryTransport();
        using var contender = CreateOutbox(store, contenderTransport, exclusiveLease: lease);

        var started = await StartTaskAsync(current, Session() with { SessionId = "current-run" }, currentIdentity);
        await Assert.ThrowsAsync<EvaluationSessionAlreadyActiveException>(() =>
            StartTaskAsync(contender, Session() with { SessionId = "contender-run" }, currentIdentity));

        Assert.Null(started.RestoredTerminal);
        Assert.Equal(currentIdentity.TaskId, ReadString(Assert.Single(transport.Bodies), TelemetryEnvelopeFieldNames.TaskId));
        Assert.Empty(contenderTransport.Bodies);
        Assert.Equal(oldTabOpen ? 2 : 1, store.Checkpoints.Count);
        Assert.Equal(oldTabOpen ? 2 : 1, lease.HeldCount);
    }

    [Fact]
    public async Task CanonicalTaskIdentity_CancelledNewStartCannotPersistOrSend()
    {
        var store = new InMemoryEvaluationTelemetryOutboxStore();
        var transport = new RecordingEvaluationTelemetryDeliveryTransport();
        var lease = new ExclusiveEvaluationTelemetryLease();
        using var outbox = CreateOutbox(store, transport, exclusiveLease: lease);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        var identity = Identity() with { TaskId = "form-1" };

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => outbox.StartTaskAsync(
            Session(), identity, EmptyPayload(), cancellation.Token));

        Assert.Empty(store.Checkpoints);
        Assert.Empty(transport.Bodies);
        Assert.Equal(0, lease.HeldCount);
    }

    [Fact]
    public async Task StartTaskAsync_DemonstrationV0UsesItsOwnDurableIdentity()
    {
        var store = new InMemoryEvaluationTelemetryOutboxStore();
        var transport = new RecordingEvaluationTelemetryDeliveryTransport();
        var outbox = CreateOutbox(store, transport);
        var identity = new EvaluationTelemetryEnvelopeIdentity(
            TelemetryEnvelopeContextDefaults.UnknownParticipantId,
            "B",
            "test-app",
            TelemetryEnvelopeContextDefaults.UnknownTaskId,
            TelemetryRecordProvenances.Demonstration);

        _ = await outbox.StartTaskAsync(
            Session(),
            identity,
            EmptyPayload(),
            CancellationToken.None);

        var body = Assert.Single(transport.Bodies);
        Assert.Equal(
            TelemetryRecordProvenances.Demonstration,
            ReadString(body, TelemetryEnvelopeFieldNames.RecordProvenance));
        Assert.Contains(":demonstration:", Assert.Single(store.Checkpoints.Keys), StringComparison.Ordinal);
    }

    [Fact]
    public async Task ProbeCheckpointWithoutCurrentBinding_IsNotRestoredOrDelivered()
    {
        // Ohne passende Sitzungsbindung darf der gespeicherte Prüflauf weder übernommen noch gesendet werden.
        var store = await CreatePersistedActiveCheckpointAsync();
        var key = Assert.Single(store.Checkpoints.Keys);
        var checkpoint = JsonNode.Parse(store.Checkpoints[key])!.AsObject();
        checkpoint["identity"]![TelemetryEnvelopeFieldNames.ParticipantId] =
            "probe-ffffffffffffffffffffffffffffffff";
        checkpoint["identity"]![TelemetryEnvelopeFieldNames.RecordProvenance] =
            TelemetryRecordProvenances.OperationalProbe;
        var probeIdentity = new EvaluationTelemetryEnvelopeIdentity(
            checkpoint["identity"]![TelemetryEnvelopeFieldNames.ParticipantId]!.GetValue<string>(),
            checkpoint["identity"]![TelemetryEnvelopeFieldNames.Condition]!.GetValue<string>(),
            checkpoint["identity"]![TelemetryEnvelopeFieldNames.ApplicationId]!.GetValue<string>(),
            checkpoint["identity"]![TelemetryEnvelopeFieldNames.TaskId]!.GetValue<string>(),
            checkpoint["identity"]![TelemetryEnvelopeFieldNames.RecordProvenance]!.GetValue<string>());
        var reboundKey = EvaluationTelemetryOutboxKeys.BuildTaskStorageKey(
            checkpoint["session_id"]!.GetValue<string>(), probeIdentity);
        checkpoint["storage_key"] = reboundKey;
        store.Delete(key);
        store.Write(reboundKey, checkpoint.ToJsonString());
        var transport = new RecordingEvaluationTelemetryDeliveryTransport();
        var restored = CreateOutbox(store, transport);

        var session = await StartTaskAsync(restored, identity: probeIdentity);

        Assert.Equal("run-1", session.SessionId);
        Assert.Equal(checkpoint.ToJsonString(), store.Checkpoints[reboundKey]);
        Assert.Empty(transport.Bodies);
    }
}
