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
        MutateStoredBody(store, "pending_events", 0, SetAbortedEndState);
        await AssertRestoreFailsBeforeTransportAsync(store);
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
        MutateStoredBody(store, "pending_events", 0, SetAbortedEndState);
        await AssertRestoreFailsBeforeTransportAsync(store);
    }

    [Theory]
    [InlineData("acknowledged_body")]
    [InlineData("accepted_receipt_body")]
    public async Task CorruptRestoredAcceptedTerminalBodyOrReceipt_FailsClosedBeforeTransport(string target)
    {
        var store = await CreatePersistedAcceptedCheckpointAsync();
        if (target == "acknowledged_body")
        {
            MutateStoredBody(store, "acknowledged_events", 1, SetAbortedEndState);
        }
        else
        {
            var (key, checkpoint) = ReadSingleCheckpoint(store);
            var receipt = checkpoint["accepted_receipt"]!.AsObject();
            receipt["body"] = ReplaceSubmittedEndState(receipt["body"]!.GetValue<string>());
            store.Write(key, checkpoint.ToJsonString());
        }

        await AssertRestoreFailsBeforeTransportAsync(store);
    }

    [Fact]
    public async Task CorruptRestoredAcceptedTerminalBodyAndReceiptTogether_FailsAgainstDurableIntentBeforeTransport()
    {
        var store = await CreatePersistedAcceptedCheckpointAsync();
        var (key, checkpoint) = ReadSingleCheckpoint(store);
        var terminal = checkpoint["acknowledged_events"]!.AsArray()[1]!.AsObject();
        var mutatedBody = ReplaceSubmittedEndState(terminal["body"]!.GetValue<string>());
        RewriteStoredBody(terminal, mutatedBody);
        var receipt = checkpoint["accepted_receipt"]!.AsObject();
        receipt["body"] = mutatedBody;
        receipt["body_sha256"] = terminal["body_sha256"]!.GetValue<string>();
        store.Write(key, checkpoint.ToJsonString());
        await AssertRestoreFailsBeforeTransportAsync(store);
    }

    [Theory]
    [InlineData("participant_finished")]
    [InlineData(TelemetryTaskTerminationClassifications.StudyDirectedAbort)]
    public async Task CorruptRestoredParticipantTerminalClassification_FailsClosedBeforeTransport(
        string terminationClassification)
    {
        var store = await CreatePersistedAcceptedCheckpointAsync();
        var (key, checkpoint) = ReadSingleCheckpoint(store);
        checkpoint["terminal_intent"]!["termination_classification"] = terminationClassification;
        store.Write(key, checkpoint.ToJsonString());
        await AssertRestoreFailsBeforeTransportAsync(store);
    }

    private static void SetAbortedEndState(JsonObject envelope)
    {
        envelope[TelemetryEnvelopeFieldNames.Data]![TelemetryPayloadProperties.EndState] =
            TelemetryTaskEndStates.Aborted;
    }

    private static string ReplaceSubmittedEndState(string body)
        => body.Replace(
            "\"end_state\":\"process_submitted\"",
            "\"end_state\":\"aborted\"",
            StringComparison.Ordinal);
}
