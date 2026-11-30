using System.Text.Json;
using System.Text.Json.Nodes;
using Sprechen.Mda.Contracts.V1.Telemetry;

namespace Sprechen.Mda.Contracts.Tests.Telemetry;

internal static class TelemetryEnvelopeTestData
{
    internal static string CreateTaskStartEnvelope(
        string participantId = "P001",
        string recordProvenance = "participant")
        => CreateEnvelope(
            TelemetryEventNames.TaskStart,
            new { canonical_transitions = Array.Empty<object>() },
            participantId,
            recordProvenance);

    internal static JsonObject CreateTaskStartEnvelopeObject()
        => JsonNode.Parse(CreateTaskStartEnvelope())!.AsObject();

    internal static string CreateNavigationEnvelope()
        => CreateEnvelope(
            TelemetryEventNames.NavigationChanged,
            new
            {
                current_field_id = "contactEmail",
                current_field_group_id = "contact",
                navigation_index = 1,
                navigation_total = 3,
                canonical_transitions = Array.Empty<object>(),
            });

    internal static string CreateCorruptedNavigationEnvelope(string corruption)
    {
        var envelope = JsonNode.Parse(CreateNavigationEnvelope())!.AsObject();
        var data = envelope[TelemetryEnvelopeFieldNames.Data]!.AsObject();
        switch (corruption)
        {
            case "extra":
                data["legacy_position"] = 1;
                break;
            case "missing":
                data.Remove("navigation_total");
                break;
            case "wrong_type":
                data["navigation_index"] = "1";
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(corruption), corruption, "Unknown corruption.");
        }

        return envelope.ToJsonString();
    }

    internal static string CreateEnvelope(
        string eventName,
        object data,
        string participantId = "P001",
        string recordProvenance = "participant")
        => JsonSerializer.Serialize(new
        {
            event_id = "0123456789abcdef0123456789abcdef",
            session_id = "abcdef0123456789abcdef0123456789",
            client_offset_ms = 0,
            participant_id = participantId,
            condition = "A",
            application_id = "sample.checkout",
            task_id = "T01",
            record_provenance = recordProvenance,
            @event = eventName,
            state_version = 1,
            data,
        });
}
