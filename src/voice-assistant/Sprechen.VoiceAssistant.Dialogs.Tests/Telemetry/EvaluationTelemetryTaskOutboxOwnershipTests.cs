using Sprechen.Mda.Contracts.V1.Telemetry;

using static Sprechen.VoiceAssistant.Dialogs.Tests.Telemetry.EvaluationTelemetryOutboxCheckpoints;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Telemetry.EvaluationTelemetryOutboxEnvelope;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Telemetry.EvaluationTelemetryTaskOutboxFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Telemetry;

[Collection(CollectionName)]
public sealed class EvaluationTelemetryTaskOutboxOwnershipTests
{
    [Fact]
    public async Task StartTaskAsync_PersistsTaskStartOnlyAfterOwningTheFullIdentityLease()
    {
        var store = new InMemoryEvaluationTelemetryOutboxStore();
        var lease = new RecordingEvaluationTelemetryExclusiveLease();
        var transport = new RecordingEvaluationTelemetryDeliveryTransport();
        transport.Enqueue(body =>
        {
            var eventId = ReadString(body, TelemetryEnvelopeFieldNames.EventId);
            Assert.Equal(
                TelemetryRecordProvenances.Participant,
                ReadString(body, TelemetryEnvelopeFieldNames.RecordProvenance));
            Assert.Contains(store.Checkpoints.Values, checkpoint => checkpoint.Contains(eventId, StringComparison.Ordinal));
            Assert.Equal(EvaluationTelemetryOutboxKeys.BuildIdentityLeaseKey(Identity()), lease.HeldLeaseKeys.Single());
            return Accepted();
        });
        var outbox = CreateOutbox(store, transport, exclusiveLease: lease);

        var session = await StartTaskAsync(outbox);

        Assert.Equal(Session().SessionId, session.SessionId);
        Assert.Single(transport.Bodies);
        Assert.Contains("sprechen.evaluation.outbox.v1:task:", Assert.Single(store.Checkpoints.Keys), StringComparison.Ordinal);
        Assert.DoesNotContain(session.SessionId, Assert.Single(lease.HeldLeaseKeys), StringComparison.Ordinal);
    }

    [Fact]
    public async Task SameIdentityInTwoTabs_LoserCannotPersistOrSendTaskStart()
    {
        var store = new InMemoryEvaluationTelemetryOutboxStore();
        var lease = new ExclusiveEvaluationTelemetryLease();
        var firstTransport = new RecordingEvaluationTelemetryDeliveryTransport();
        var first = CreateOutbox(store, firstTransport, exclusiveLease: lease);
        var secondTransport = new RecordingEvaluationTelemetryDeliveryTransport();
        var second = CreateOutbox(store, secondTransport, exclusiveLease: lease);

        _ = await StartTaskAsync(first);
        await Assert.ThrowsAsync<EvaluationSessionAlreadyActiveException>(() => StartTaskAsync(second));

        Assert.Single(firstTransport.Bodies);
        Assert.Empty(secondTransport.Bodies);
        Assert.Single(store.Checkpoints);
    }

    [Fact]
    public async Task TwoRestoredTabs_UseOneBrowserWideOwnerAndDoNotResurrectTheCheckpoint()
    {
        var store = await CreatePersistedActiveCheckpointAsync();
        var lease = new ExclusiveEvaluationTelemetryLease();
        var firstTransport = new RecordingEvaluationTelemetryDeliveryTransport();
        var first = CreateOutbox(store, firstTransport, exclusiveLease: lease);
        var secondTransport = new RecordingEvaluationTelemetryDeliveryTransport();
        var second = CreateOutbox(store, secondTransport, exclusiveLease: lease);

        var restored = await StartTaskAsync(first, Session() with { SessionId = "first-proposal" });
        await Assert.ThrowsAsync<EvaluationSessionAlreadyActiveException>(
            () => StartTaskAsync(second, Session() with { SessionId = "second-proposal" }));

        Assert.Equal(Session().SessionId, restored.SessionId);
        Assert.Equal(
            ParticipantTaskTerminationClassification.SessionAbandoned,
            Assert.IsType<EvaluationSessionRestoredTerminal>(restored.RestoredTerminal).TerminationClassification);
        Assert.Empty(secondTransport.Bodies);
        Assert.Single(store.Checkpoints);

        var acceptance = await restored.RestoredTerminal.Acceptance;
        await first.CommitTaskAsync(acceptance, CancellationToken.None);
        await WaitUntilAsync(() => store.Checkpoints.Count == 0);
        await WaitUntilAsync(() => lease.HeldCount == 0);

        var fresh = await StartTaskAsync(second, Session() with { SessionId = "fresh-run" });

        Assert.Equal("fresh-run", fresh.SessionId);
        Assert.Single(secondTransport.Bodies);
        Assert.Equal(TelemetryEventNames.TaskEnd, ReadString(Assert.Single(firstTransport.Bodies), TelemetryEnvelopeFieldNames.Event));
        Assert.Single(store.Checkpoints);
    }

    [Fact]
    public async Task TabInitializedBehindRestoredOwner_CanAdoptTerminalAfterThatOwnerCloses()
    {
        var store = await CreatePersistedActiveCheckpointAsync();
        var lease = new ExclusiveEvaluationTelemetryLease();
        var first = CreateOutbox(
            store,
            new RecordingEvaluationTelemetryDeliveryTransport(),
            exclusiveLease: lease);
        var secondTransport = new RecordingEvaluationTelemetryDeliveryTransport();
        var second = CreateOutbox(store, secondTransport, exclusiveLease: lease);

        var firstRestored = await StartTaskAsync(first, Session() with { SessionId = "first-proposal" });
        await Assert.ThrowsAsync<EvaluationSessionAlreadyActiveException>(
            () => StartTaskAsync(second, Session() with { SessionId = "blocked-proposal" }));

        first.Dispose();
        await WaitUntilAsync(() => lease.HeldCount == 0);

        var adopted = await StartTaskAsync(second, Session() with { SessionId = "second-proposal" });

        Assert.Equal(firstRestored.SessionId, adopted.SessionId);
        Assert.Equal(
            ParticipantTaskTerminationClassification.SessionAbandoned,
            Assert.IsType<EvaluationSessionRestoredTerminal>(adopted.RestoredTerminal).TerminationClassification);
        var acceptance = await adopted.RestoredTerminal.Acceptance;
        await second.CommitTaskAsync(acceptance, CancellationToken.None);
        await WaitUntilAsync(() => store.Checkpoints.Count == 0);
        Assert.Empty(secondTransport.Bodies);
    }

    [Fact]
    public async Task SameProcessSecondStartCannotResumeAnActiveDialog()
    {
        var store = new InMemoryEvaluationTelemetryOutboxStore();
        var transport = new RecordingEvaluationTelemetryDeliveryTransport();
        var outbox = CreateOutbox(store, transport);
        _ = await StartTaskAsync(outbox);
        var proposed = Session() with { SessionId = "second-run" };

        await Assert.ThrowsAsync<EvaluationSessionAlreadyActiveException>(() => StartTaskAsync(outbox, proposed));
        Assert.Single(transport.Bodies);
    }

    [Fact]
    public async Task IdentityLease_RemainsHeldThroughTaskEnd204UntilApplicationCommitAndClear()
    {
        var store = new InMemoryEvaluationTelemetryOutboxStore();
        var lease = new ExclusiveEvaluationTelemetryLease();
        var terminalTransport = new BlockingTerminalEvaluationTelemetryDeliveryTransport();
        var first = CreateOutbox(store, terminalTransport, exclusiveLease: lease);
        var firstSession = await StartTaskAsync(first);
        var endTask = first.RequestTaskEndAsync(firstSession, Identity(), SuccessfulOutcome(), CancellationToken.None);
        await terminalTransport.TerminalObserved;

        var contenderTransport = new RecordingEvaluationTelemetryDeliveryTransport();
        var contender = CreateOutbox(store, contenderTransport, exclusiveLease: lease);
        await Assert.ThrowsAsync<EvaluationSessionAlreadyActiveException>(() => StartTaskAsync(contender));
        Assert.False(endTask.IsCompleted);

        terminalTransport.AcceptTerminal();
        var acceptance = Assert.IsType<EvaluationSessionAcceptance>(await endTask);
        await Assert.ThrowsAsync<EvaluationSessionAlreadyActiveException>(() => StartTaskAsync(contender));

        await first.CommitTaskAsync(acceptance, CancellationToken.None);
        await WaitUntilAsync(() => store.Checkpoints.Count == 0);
        await WaitUntilAsync(() => lease.HeldCount == 0);
        var nextSession = await StartTaskAsync(contender);

        Assert.Equal(Session().SessionId, nextSession.SessionId);
        Assert.Single(contenderTransport.Bodies);
    }
}
