using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using Sprechen.Mda.Contracts.V1.Telemetry;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Telemetry;

internal static class EvaluationTelemetryOutboxCheckpointEditor
{
    internal static void MutateStoredBody(
        InMemoryEvaluationTelemetryOutboxStore store,
        string collectionName,
        int index,
        Action<JsonObject> mutation)
    {
        MutateStoredBodyText(store, collectionName, index, body =>
        {
            var envelope = JsonNode.Parse(body)!.AsObject();
            mutation(envelope);
            return envelope.ToJsonString();
        });
    }

    internal static void MutateStoredBodyText(
        InMemoryEvaluationTelemetryOutboxStore store,
        string collectionName,
        int index,
        Func<string, string> mutation)
    {
        var key = Assert.Single(store.Checkpoints.Keys);
        var checkpoint = JsonNode.Parse(store.Checkpoints[key])!.AsObject();
        var storedEvent = checkpoint[collectionName]!.AsArray()[index]!.AsObject();
        var mutatedBody = mutation(storedEvent["body"]!.GetValue<string>());
        storedEvent["body"] = mutatedBody;
        storedEvent["body_sha256"] = Convert.ToHexStringLower(
            SHA256.HashData(Encoding.UTF8.GetBytes(mutatedBody)));
        store.Write(key, checkpoint.ToJsonString());
    }

    internal static void MutateStoredEventStateVersion(
        InMemoryEvaluationTelemetryOutboxStore store,
        string collectionName,
        int index,
        int stateVersion)
    {
        var key = Assert.Single(store.Checkpoints.Keys);
        var checkpoint = JsonNode.Parse(store.Checkpoints[key])!.AsObject();
        var storedEvent = checkpoint[collectionName]!.AsArray()[index]!.AsObject();
        storedEvent["state_version"] = stateVersion;
        var envelope = JsonNode.Parse(storedEvent["body"]!.GetValue<string>())!.AsObject();
        envelope[TelemetryEnvelopeFieldNames.StateVersion] = stateVersion;
        var mutatedBody = envelope.ToJsonString();
        storedEvent["body"] = mutatedBody;
        storedEvent["body_sha256"] = Convert.ToHexStringLower(
            SHA256.HashData(Encoding.UTF8.GetBytes(mutatedBody)));
        store.Write(key, checkpoint.ToJsonString());
    }
}
