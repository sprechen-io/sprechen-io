using static Sprechen.VoiceAssistant.Dialogs.Tests.Telemetry.EvaluationTelemetryTaskOutboxFixture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Telemetry.EvaluationTelemetryOutboxCheckpoints;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Telemetry;

[Collection(CollectionName)]
public sealed class EvaluationTelemetryTaskOutboxCommitReleaseTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Commit_WaitsForReleaseAndKeepsDurableSuccessIfReleaseFails(bool failRelease)
    {
        var store = new InMemoryEvaluationTelemetryOutboxStore();
        var lease = new GatedEvaluationTelemetryLease(failRelease);
        var transport = new RecordingEvaluationTelemetryDeliveryTransport();
        using var outbox = CreateOutbox(store, transport, exclusiveLease: lease);
        using var contender = CreateOutbox(store, transport, exclusiveLease: lease);
        var session = await StartTaskAsync(outbox).WaitAsync(Timeout);
        var acceptance = Assert.IsType<EvaluationSessionAcceptance>(await outbox.RequestTaskEndAsync(
            session, Identity(), SuccessfulOutcome(), CancellationToken.None).WaitAsync(Timeout));

        var next = Session() with { SessionId = "next-run" };
        var commit = outbox.CommitTaskAsync(acceptance, CancellationToken.None);
        Task retry;
        try
        {
            await lease.ReleaseStarted.WaitAsync(Timeout);
            Assert.Empty(store.Checkpoints);
            await AssertBusyAsync(outbox, next);
            await AssertBusyAsync(contender, next);
            Assert.False(commit.IsCompleted);
            retry = outbox.CommitTaskAsync(acceptance, CancellationToken.None);
            Assert.False(retry.IsCompleted);
            Assert.Equal(1, lease.AcquisitionCount);
            Assert.Equal(2, lease.AcquisitionAttempts);
        }
        finally
        {
            lease.FinishRelease();
        }

        await Task.WhenAll(commit, retry).WaitAsync(Timeout);
        Assert.Empty(store.Checkpoints);
        Assert.Equal(2, transport.Bodies.Count);
        if (failRelease)
        {
            Assert.Equal(1, lease.HeldCount);
            await AssertBusyAsync(outbox, next);
            Assert.Equal(3, lease.AcquisitionAttempts);
            Assert.Equal(1, lease.AcquisitionCount);
            return;
        }

        Assert.Equal(0, lease.HeldCount);
        var fresh = await StartTaskAsync(outbox, next).WaitAsync(Timeout);
        Assert.Equal(next.SessionId, fresh.SessionId);
        Assert.Null(fresh.RestoredTerminal);
        Assert.Equal(2, lease.AcquisitionCount);
    }

    [Fact]
    public async Task RestoredCommittedReceipt_CommitRemainsPendingThroughRelease()
    {
        var store = await CreateHistoricalCheckpointAsync(EvaluationTelemetryOutboxPhases.Committed, Identity())
            .WaitAsync(Timeout);
        var lease = new GatedEvaluationTelemetryLease(failRelease: false);
        var transport = new RecordingEvaluationTelemetryDeliveryTransport();
        using var outbox = CreateOutbox(store, transport, exclusiveLease: lease);
        var restored = await StartTaskAsync(outbox).WaitAsync(Timeout);
        var acceptance = await Assert.IsType<EvaluationSessionRestoredTerminal>(restored.RestoredTerminal)
            .Acceptance.WaitAsync(Timeout);
        var commit = outbox.CommitTaskAsync(acceptance, CancellationToken.None);
        try
        {
            await lease.ReleaseStarted.WaitAsync(Timeout);
            Assert.False(commit.IsCompleted);
        }
        finally
        {
            lease.FinishRelease();
        }

        await commit.WaitAsync(Timeout);
        Assert.Empty(store.Checkpoints);
        Assert.Empty(transport.Bodies);
    }

    private static Task AssertBusyAsync(EvaluationTelemetryTaskOutbox outbox, EvaluationSession session)
        => Assert.ThrowsAsync<EvaluationSessionAlreadyActiveException>(
            () => StartTaskAsync(outbox, session).WaitAsync(Timeout));
}
