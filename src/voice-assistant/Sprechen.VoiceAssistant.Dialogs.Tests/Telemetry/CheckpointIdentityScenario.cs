using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Sprechen.Mda.Contracts.V1.Preflight;
using Sprechen.Mda.Contracts.V1.Telemetry;
using Sprechen.VoiceAssistant.EvaluationTelemetry;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Telemetry;

internal static class CheckpointIdentityScenario
{
    private static readonly JsonSerializerOptions CheckpointSerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        PropertyNameCaseInsensitive = false,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    };

    internal static async Task<(EvaluationTelemetryCheckpointValidator Validator, string StorageKey, EvaluationTelemetryOutboxCheckpoint Checkpoint)>
        RestoreAsync(string? member = null, string? value = null)
    {
        var store = await EvaluationTelemetryOutboxCheckpoints.CreatePersistedActiveCheckpointAsync();
        var checkpoint = JsonNode.Parse(Assert.Single(store.Checkpoints.Values))!.AsObject();
        if (member is not null)
        {
            var identity = checkpoint["identity"]!.AsObject();
            identity[member] = value;
            foreach (var collectionName in new[] { "acknowledged_events", "pending_events" })
            {
                foreach (var storedEvent in checkpoint[collectionName]!.AsArray())
                {
                    RewriteBodyMember(storedEvent!.AsObject(), member, value!);
                }
            }
        }

        var storageKey = EvaluationTelemetryOutboxKeys.BuildTaskStorageKey(
            checkpoint["session_id"]!.GetValue<string>(),
            ReadIdentity(checkpoint));
        checkpoint["storage_key"] = storageKey;

        return (
            new EvaluationTelemetryCheckpointValidator(
                new EvaluationSessionTelemetryPayloads(),
                new EvaluationTelemetryCheckpointEventValidator(new TelemetryEnvelopeSchemaValidator()),
                new OperationalProbeSession()),
            storageKey,
            JsonSerializer.Deserialize<EvaluationTelemetryOutboxCheckpoint>(
                checkpoint.ToJsonString(),
                CheckpointSerializerOptions)!);
    }

    private static EvaluationTelemetryEnvelopeIdentity ReadIdentity(JsonObject checkpoint)
    {
        var identity = checkpoint["identity"]!.AsObject();
        return new EvaluationTelemetryEnvelopeIdentity(
            identity[TelemetryEnvelopeFieldNames.ParticipantId]!.GetValue<string>(),
            identity[TelemetryEnvelopeFieldNames.Condition]!.GetValue<string>(),
            identity[TelemetryEnvelopeFieldNames.ApplicationId]!.GetValue<string>(),
            identity[TelemetryEnvelopeFieldNames.TaskId]!.GetValue<string>(),
            identity[TelemetryEnvelopeFieldNames.RecordProvenance]!.GetValue<string>());
    }

    private static void RewriteBodyMember(JsonObject storedEvent, string member, string value)
    {
        var envelope = JsonNode.Parse(storedEvent["body"]!.GetValue<string>())!.AsObject();
        envelope[member] = value;
        EvaluationTelemetryOutboxCheckpointEditor.RewriteStoredBody(storedEvent, envelope.ToJsonString());
    }
}
