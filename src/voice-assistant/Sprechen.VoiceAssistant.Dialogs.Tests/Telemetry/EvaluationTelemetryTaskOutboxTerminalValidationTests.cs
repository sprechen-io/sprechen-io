using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using Sprechen.Mda.Contracts.V1.Telemetry;

using static Sprechen.VoiceAssistant.Dialogs.Tests.Telemetry.EvaluationTelemetryOutboxCheckpointEditor;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Telemetry.EvaluationTelemetryOutboxCheckpoints;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Telemetry.EvaluationTelemetryTaskOutboxFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Telemetry;

[Collection(CollectionName)]
public sealed class EvaluationTelemetryTaskOutboxTerminalValidationTests
{
    [Fact]
    public async Task CorruptRestoredPendingTerminalBody_FailsClosedBeforeTransport()
    {
        var store = await CreatePersistedEndingCheckpointAsync();
        MutateStoredBody(store, "pending_events", 0, envelope =>
        {
            envelope[TelemetryEnvelopeFieldNames.Data]![TelemetryPayloadProperties.EndState] =
                TelemetryTaskEndStates.Aborted;
        });
        var transport = new RecordingEvaluationTelemetryDeliveryTransport();
        var restored = CreateOutbox(store, transport);

        await Assert.ThrowsAsync<InvalidDataException>(() => StartTaskAsync(restored));

        Assert.Empty(transport.Bodies);
    }

    [Fact]
    public async Task CorruptRestoredFaultedTerminalBody_FailsClosedBeforeTransport()
    {
        var store = new InMemoryEvaluationTelemetryOutboxStore();
        var initialTransport = new RecordingEvaluationTelemetryDeliveryTransport();
        initialTransport.Enqueue(Accepted());
        initialTransport.Enqueue(
            new EvaluationTelemetryDeliveryResult(EvaluationTelemetryDeliveryStatus.PermanentFailure, 422));
        var initial = CreateOutbox(store, initialTransport);
        var session = await StartTaskAsync(initial);
        await Assert.ThrowsAsync<EvaluationTelemetryDeliveryRejectedException>(
            () => initial.RequestTaskEndAsync(session, Identity(), SuccessfulOutcome(), CancellationToken.None));
        MutateStoredBody(store, "pending_events", 0, envelope =>
        {
            envelope[TelemetryEnvelopeFieldNames.Data]![TelemetryPayloadProperties.EndState] =
                TelemetryTaskEndStates.Aborted;
        });
        var restoredTransport = new RecordingEvaluationTelemetryDeliveryTransport();
        var restored = CreateOutbox(store, restoredTransport);

        await Assert.ThrowsAsync<InvalidDataException>(() => StartTaskAsync(restored));

        Assert.Empty(restoredTransport.Bodies);
    }

    [Theory]
    [InlineData("acknowledged_body")]
    [InlineData("accepted_receipt_body")]
    public async Task CorruptRestoredAcceptedTerminalBodyOrReceipt_FailsClosedBeforeTransport(string target)
    {
        var store = await CreatePersistedAcceptedCheckpointAsync();
        if (target == "acknowledged_body")
        {
            MutateStoredBody(store, "acknowledged_events", 1, envelope =>
            {
                envelope[TelemetryEnvelopeFieldNames.Data]![TelemetryPayloadProperties.EndState] =
                TelemetryTaskEndStates.Aborted;
            });
        }
        else
        {
            var key = Assert.Single(store.Checkpoints.Keys);
            var checkpoint = JsonNode.Parse(store.Checkpoints[key])!.AsObject();
            var receipt = checkpoint["accepted_receipt"]!.AsObject();
            receipt["body"] = receipt["body"]!.GetValue<string>().Replace(
                "\"end_state\":\"process_submitted\"",
                "\"end_state\":\"aborted\"",
                StringComparison.Ordinal);
            store.Write(key, checkpoint.ToJsonString());
        }

        var transport = new RecordingEvaluationTelemetryDeliveryTransport();
        var restored = CreateOutbox(store, transport);

        await Assert.ThrowsAsync<InvalidDataException>(() => StartTaskAsync(restored));
        Assert.Empty(transport.Bodies);
    }

    [Fact]
    public async Task CorruptRestoredAcceptedTerminalBodyAndReceiptTogether_FailsAgainstDurableIntentBeforeTransport()
    {
        var store = await CreatePersistedAcceptedCheckpointAsync();
        var key = Assert.Single(store.Checkpoints.Keys);
        var checkpoint = JsonNode.Parse(store.Checkpoints[key])!.AsObject();
        var terminal = checkpoint["acknowledged_events"]!.AsArray()[1]!.AsObject();
        var mutatedBody = terminal["body"]!.GetValue<string>().Replace(
            "\"end_state\":\"process_submitted\"",
            "\"end_state\":\"aborted\"",
            StringComparison.Ordinal);
        var mutatedHash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(mutatedBody)));
        terminal["body"] = mutatedBody;
        terminal["body_sha256"] = mutatedHash;
        var receipt = checkpoint["accepted_receipt"]!.AsObject();
        receipt["body"] = mutatedBody;
        receipt["body_sha256"] = mutatedHash;
        store.Write(key, checkpoint.ToJsonString());
        var transport = new RecordingEvaluationTelemetryDeliveryTransport();
        var restored = CreateOutbox(store, transport);

        await Assert.ThrowsAsync<InvalidDataException>(() => StartTaskAsync(restored));

        Assert.Empty(transport.Bodies);
    }

    [Theory]
    [InlineData("participant_finished")]
    [InlineData(TelemetryTaskTerminationClassifications.StudyDirectedAbort)]
    public async Task CorruptRestoredParticipantTerminalClassification_FailsClosedBeforeTransport(
        string terminationClassification)
    {
        var store = await CreatePersistedAcceptedCheckpointAsync();
        var key = Assert.Single(store.Checkpoints.Keys);
        var checkpoint = JsonNode.Parse(store.Checkpoints[key])!.AsObject();
        checkpoint["terminal_intent"]!["termination_classification"] = terminationClassification;
        store.Write(key, checkpoint.ToJsonString());
        var transport = new RecordingEvaluationTelemetryDeliveryTransport();
        var restored = CreateOutbox(store, transport);

        await Assert.ThrowsAsync<InvalidDataException>(() => StartTaskAsync(restored));

        Assert.Empty(transport.Bodies);
    }
}
