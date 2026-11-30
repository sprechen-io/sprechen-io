using System.Text.Json;
using Sprechen.Mda.Contracts.V1.Telemetry;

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
}
