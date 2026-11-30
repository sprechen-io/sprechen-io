using System.Text.Json.Nodes;
using Sprechen.Mda.Contracts.V1.Telemetry;

using static Sprechen.VoiceAssistant.Dialogs.Tests.Telemetry.EvaluationTelemetryOutboxCheckpointEditor;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Telemetry.EvaluationTelemetryOutboxCheckpoints;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Telemetry.EvaluationTelemetryTaskOutboxFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Telemetry;

[Collection(CollectionName)]
public sealed class EvaluationTelemetryTaskOutboxCheckpointValidationTests
{
    [Fact]
    public async Task CorruptRestoredBodyIdentity_FailsClosedWithoutFetching()
    {
        var store = await CreatePersistedActiveCheckpointAsync();
        MutateStoredBody(store, "acknowledged_events", 0, envelope =>
        {
            envelope[TelemetryEnvelopeFieldNames.ParticipantId] = "P999";
        });
        var transport = new RecordingEvaluationTelemetryDeliveryTransport();
        var restored = CreateOutbox(store, transport);

        await Assert.ThrowsAsync<InvalidDataException>(() => StartTaskAsync(restored));

        Assert.Empty(transport.Bodies);
    }

    [Fact]
    public async Task CorruptRestoredBodyProvenance_FailsClosedWithoutFetching()
    {
        var store = await CreatePersistedActiveCheckpointAsync();
        MutateStoredBody(store, "acknowledged_events", 0, envelope =>
        {
            envelope[TelemetryEnvelopeFieldNames.RecordProvenance] =
                TelemetryRecordProvenances.OperationalProbe;
        });
        var transport = new RecordingEvaluationTelemetryDeliveryTransport();
        var restored = CreateOutbox(store, transport);

        await Assert.ThrowsAsync<InvalidDataException>(() => StartTaskAsync(restored));

        Assert.Empty(transport.Bodies);
    }

    [Theory]
    [InlineData("extra")]
    [InlineData("missing")]
    [InlineData("wrong_type")]
    [InlineData("duplicate")]
    public async Task CorruptRestoredAcknowledgedEventData_FailsClosedBeforeTransport(string corruption)
    {
        var store = await CreatePersistedFocusCheckpointAsync();
        if (corruption == "duplicate")
        {
            MutateStoredBodyText(
                store,
                "acknowledged_events",
                1,
                body => body.Replace(
                    "\"field_id\":\"field-1\"",
                    "\"field_id\":\"field-1\",\"field_id\":\"field-2\"",
                    StringComparison.Ordinal));
        }
        else
        {
            MutateStoredBody(store, "acknowledged_events", 1, envelope =>
            {
                var data = envelope[TelemetryEnvelopeFieldNames.Data]!.AsObject();
                switch (corruption)
                {
                    case "extra":
                        data["unmodeled"] = true;
                        break;
                    case "missing":
                        data.Remove(TelemetryPayloadProperties.FieldId);
                        break;
                    case "wrong_type":
                        data[TelemetryPayloadProperties.FieldId] = 42;
                        break;
                    default:
                        throw new ArgumentOutOfRangeException(nameof(corruption), corruption, "Unknown test corruption.");
                }
            });
        }

        var transport = new RecordingEvaluationTelemetryDeliveryTransport();
        var restored = CreateOutbox(store, transport);

        await Assert.ThrowsAsync<InvalidDataException>(() => StartTaskAsync(restored));

        Assert.Empty(transport.Bodies);
    }

    [Fact]
    public async Task DuplicateRestoredIdentity_FailsClosedWithoutFetching()
    {
        var store = await CreatePersistedActiveCheckpointAsync();
        var originalKey = Assert.Single(store.Checkpoints.Keys);
        var duplicateSessionId = "duplicate-run";
        var duplicateKey = EvaluationTelemetryOutboxKeys.BuildTaskStorageKey(duplicateSessionId, Identity());
        var duplicate = JsonNode.Parse(store.Checkpoints[originalKey])!.AsObject();
        duplicate["storage_key"] = duplicateKey;
        duplicate["session_id"] = duplicateSessionId;
        store.Write(duplicateKey, duplicate.ToJsonString());
        var transport = new RecordingEvaluationTelemetryDeliveryTransport();
        var restored = CreateOutbox(store, transport);

        await Assert.ThrowsAsync<InvalidDataException>(() => StartTaskAsync(restored));

        Assert.Empty(transport.Bodies);
    }

    [Fact]
    public async Task DuplicateRestoredCheckpointMember_FailsClosedWithoutFetching()
    {
        var store = await CreatePersistedActiveCheckpointAsync();
        var key = Assert.Single(store.Checkpoints.Keys);
        // Die aktuelle Speicherversion bestimmt den zu ersetzenden Membernamen. Die folgende Prüfung stellt sicher, dass die Mutation tatsächlich greift.
        var versionMember = "\"schema_version\":" + EvaluationTelemetryCheckpointValidator.SchemaVersion;
        var checkpoint = store.Checkpoints[key];
        Assert.Contains(versionMember, checkpoint, StringComparison.Ordinal);
        store.Write(
            key,
            checkpoint.Replace(
                versionMember,
                versionMember + "," + versionMember,
                StringComparison.Ordinal));
        var transport = new RecordingEvaluationTelemetryDeliveryTransport();
        var restored = CreateOutbox(store, transport);

        await Assert.ThrowsAsync<InvalidDataException>(() => StartTaskAsync(restored));

        Assert.Empty(transport.Bodies);
    }
}
