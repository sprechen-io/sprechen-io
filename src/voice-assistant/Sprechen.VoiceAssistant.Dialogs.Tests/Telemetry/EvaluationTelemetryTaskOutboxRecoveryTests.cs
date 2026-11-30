using System.Text.Json;
using System.Text.Json.Nodes;
using Sprechen.Mda.Contracts.V1.Telemetry;

using static Sprechen.VoiceAssistant.Dialogs.Tests.Telemetry.EvaluationTelemetryOutboxCheckpointEditor;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Telemetry.EvaluationTelemetryOutboxCheckpoints;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Telemetry.EvaluationTelemetryOutboxEnvelope;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Telemetry.EvaluationTelemetryTaskOutboxFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Telemetry;

[Collection(CollectionName)]
public sealed class EvaluationTelemetryTaskOutboxRecoveryTests
{
    [Fact]
    public async Task ActiveRestore_ClosesAsSessionAbandonedBeforeASeparateRunCanStart()
    {
        var store = new InMemoryEvaluationTelemetryOutboxStore();
        var initial = CreateOutbox(store, new RecordingEvaluationTelemetryDeliveryTransport());
        var initialSession = await StartTaskAsync(initial);
        await WaitUntilAsync(() => AcknowledgedEventCount(store) == 1);
        initial.Dispose();

        var restoredTransport = new RecordingEvaluationTelemetryDeliveryTransport();
        var restored = CreateOutbox(store, restoredTransport);
        var proposed = Session() with { SessionId = "new-run" };
        var restoredSession = await StartTaskAsync(restored, proposed);
        await Assert.ThrowsAsync<EvaluationSessionAlreadyActiveException>(() => StartTaskAsync(restored, proposed));

        Assert.Equal(initialSession.SessionId, restoredSession.SessionId);
        Assert.Equal(
            ParticipantTaskTerminationClassification.SessionAbandoned,
            Assert.IsType<EvaluationSessionRestoredTerminal>(restoredSession.RestoredTerminal).TerminationClassification);
        var terminalBody = Assert.Single(restoredTransport.Bodies);
        using (var document = JsonDocument.Parse(terminalBody))
        {
            var data = document.RootElement.GetProperty(TelemetryEnvelopeFieldNames.Data);
            Assert.Equal(TelemetryEventNames.TaskEnd, document.RootElement.GetProperty(TelemetryEnvelopeFieldNames.Event).GetString());
            Assert.Equal(TelemetryTaskEndStates.NotSubmitted, data.GetProperty(TelemetryPayloadProperties.EndState).GetString());
        }

        var acceptance = await restoredSession.RestoredTerminal.Acceptance;
        await restored.CommitTaskAsync(acceptance, CancellationToken.None);
        await WaitUntilAsync(() => store.Checkpoints.Count == 0);
        var fresh = await StartTaskAsync(restored, proposed);
        Assert.Equal("new-run", fresh.SessionId);
        Assert.Null(fresh.RestoredTerminal);
    }

    [Fact]
    public async Task AcceptedTerminalWithFailedLocalClear_RetainsExactReceiptAndRestoresAsCommittedWithoutRedelivery()
    {
        var (store, acceptedTerminalBody) = await CreateCommittedCheckpointAfterFailedClearAsync();
        var committed = Assert.Single(store.Checkpoints.Values);
        Assert.Contains("\"phase\":\"committed\"", committed, StringComparison.Ordinal);
        Assert.Contains(JsonSerializer.Serialize(acceptedTerminalBody), committed, StringComparison.Ordinal);
        var restoredTransport = new RecordingEvaluationTelemetryDeliveryTransport();
        var restored = CreateOutbox(store, restoredTransport);

        var restoredSession = await StartTaskAsync(restored, Session() with { SessionId = "run-2" });
        var restoredTerminal = Assert.IsType<EvaluationSessionRestoredTerminal>(restoredSession.RestoredTerminal);
        var acceptance = await restoredTerminal.Acceptance;

        Assert.Empty(restoredTransport.Bodies);
        await restored.CommitTaskAsync(acceptance, CancellationToken.None);
        Assert.Empty(store.Checkpoints);

        _ = await StartTaskAsync(restored, Session() with { SessionId = "run-2" });

        var body = Assert.Single(restoredTransport.Bodies);
        Assert.Equal(TelemetryEventNames.TaskStart, ReadString(body, TelemetryEnvelopeFieldNames.Event));
    }

    [Fact]
    public async Task AcceptedTerminalAfterProcessLoss_IsAdoptedOnceAndCommittedWithoutRedelivery()
    {
        var store = await CreatePersistedAcceptedCheckpointAsync();
        var restoredTransport = new RecordingEvaluationTelemetryDeliveryTransport();
        var restored = CreateOutbox(store, restoredTransport);

        var restoredSession = await StartTaskAsync(restored, Session() with { SessionId = "new-run" });
        var restoredTerminal = Assert.IsType<EvaluationSessionRestoredTerminal>(restoredSession.RestoredTerminal);
        var acceptance = await restoredTerminal.Acceptance;

        Assert.Equal(Session().SessionId, acceptance.SessionId);
        Assert.Equal(ParticipantTaskTerminationClassification.Completed, restoredTerminal.TerminationClassification);
        Assert.Empty(restoredTransport.Bodies);
        await Assert.ThrowsAsync<EvaluationSessionAlreadyActiveException>(
            () => StartTaskAsync(restored, Session() with { SessionId = "another-run" }));

        await restored.CommitTaskAsync(acceptance, CancellationToken.None);
        await WaitUntilAsync(() => store.Checkpoints.Count == 0);
    }

    [Fact]
    public async Task Restore_KeyDisappearsBetweenEnumerationAndLeasedRead_IsBenignAndStartsFresh()
    {
        var seed = await CreatePersistedActiveCheckpointAsync();
        var disappearingKey = Assert.Single(seed.Checkpoints.Keys);
        var store = new DisappearingAfterEnumerationStore(seed, disappearingKey);
        var transport = new RecordingEvaluationTelemetryDeliveryTransport();
        var restored = CreateOutbox(store, transport);

        var session = await StartTaskAsync(restored, Session() with { SessionId = "fresh-run" });

        Assert.Equal("fresh-run", session.SessionId);
        var body = Assert.Single(transport.Bodies);
        Assert.Equal(TelemetryEventNames.TaskStart, ReadString(body, TelemetryEnvelopeFieldNames.Event));
    }

    [Fact]
    public async Task Restore_CorruptIdentityIsQuarantinedWithoutBlockingAnotherIdentity()
    {
        var store = await CreatePersistedActiveCheckpointAsync();
        MutateStoredBody(store, "acknowledged_events", 0, envelope =>
        {
            envelope[TelemetryEnvelopeFieldNames.ParticipantId] = "P999";
        });
        var transport = new RecordingEvaluationTelemetryDeliveryTransport();
        var restored = CreateOutbox(store, transport);
        var otherIdentity = Identity() with { TaskId = "T02" };

        var session = await restored.StartTaskAsync(
            Session() with { SessionId = "other-run" },
            otherIdentity,
            EmptyPayload(),
            CancellationToken.None);

        Assert.Equal("other-run", session.SessionId);
        Assert.Single(transport.Bodies);
        await Assert.ThrowsAsync<InvalidDataException>(() => StartTaskAsync(restored));
    }

    [Fact]
    public async Task SupersededV9Checkpoint_IsNotReadByTheV1Outbox()
    {
        // Das versionsabhängige Schlüsselpräfix hält ältere Speicherformen aus dem aktuellen Wiederanlauf heraus.
        var store = new InMemoryEvaluationTelemetryOutboxStore();
        store.Write("sprechen.evaluation.outbox.v9:task:old", "{}");
        var transport = new RecordingEvaluationTelemetryDeliveryTransport();
        var outbox = CreateOutbox(store, transport);

        _ = await StartTaskAsync(outbox);

        Assert.Single(transport.Bodies);
        Assert.Contains(store.Checkpoints.Keys, key => key.StartsWith("sprechen.evaluation.outbox.v1:", StringComparison.Ordinal));
    }

    private static async Task<(InMemoryEvaluationTelemetryOutboxStore Store, string TerminalBody)>
        CreateCommittedCheckpointAfterFailedClearAsync()
    {
        var store = new InMemoryEvaluationTelemetryOutboxStore { DeleteFailuresRemaining = 1 };
        var transport = new RecordingEvaluationTelemetryDeliveryTransport();
        var cleanupRetry = new BlockingEvaluationTelemetryRetryDelay();
        var outbox = CreateOutbox(store, transport, retryDelay: cleanupRetry);
        var session = await StartTaskAsync(outbox);
        await WaitUntilAsync(() => AcknowledgedEventCount(store) == 1);

        var acceptance = Assert.IsType<EvaluationSessionAcceptance>(
            await outbox.RequestTaskEndAsync(session, Identity(), SuccessfulOutcome(), CancellationToken.None));
        var commitTask = outbox.CommitTaskAsync(acceptance, CancellationToken.None);
        await cleanupRetry.WaitObserved;
        Assert.False(commitTask.IsCompleted);

        var terminalBody = transport.Bodies.Single(
            body => ReadString(body, TelemetryEnvelopeFieldNames.Event) == TelemetryEventNames.TaskEnd);
        Assert.Single(store.Checkpoints);
        outbox.Dispose();
        await Assert.ThrowsAsync<ObjectDisposedException>(() => commitTask);
        return (store, terminalBody);
    }
}
