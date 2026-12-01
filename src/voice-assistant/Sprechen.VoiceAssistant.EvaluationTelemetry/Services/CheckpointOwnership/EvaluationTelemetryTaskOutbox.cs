using System.Text.Json;
using Microsoft.Extensions.Logging;
using Sprechen.Mda.Contracts.V1.Telemetry;

namespace Sprechen.VoiceAssistant.EvaluationTelemetry;

/// <summary>
/// Verwaltet gespeicherte Aufgabenereignisse, ihre exklusive Verarbeitung und den Versand unveränderter Ereignishüllen.
/// </summary>
internal sealed partial class EvaluationTelemetryTaskOutbox
{
    // Das Zustellungsprotokoll übernimmt seine Platzhalter aus der gemeinsamen Hüllfeldliste. Die Positionsargumente in LogEnqueued müssen dazu passen.
    private const string DeliveryEnqueuedMessageTemplate =
        "evaluation_delivery_enqueued " + EvaluationTelemetryLogTemplate.EnvelopeMemberPlaceholders;

    private EvaluationTelemetryOutboxCheckpoint? LoadIdentityCheckpoint(
        EvaluationTelemetryEnvelopeIdentity identity)
    {
        var matchingKeys = _infrastructure.Store.ListKeys()
            .Where(static key => key.StartsWith(EvaluationTelemetryOutboxKeys.StorageKeyPrefix, StringComparison.Ordinal))
            .Where(key => EvaluationTelemetryOutboxKeys.TryReadTaskIdentity(key, out var keyIdentity, out _)
                && keyIdentity == identity)
            .ToArray();
        if (matchingKeys.Length > 1)
        {
            throw new JsonException("More than one evaluation checkpoint exists for the same task identity.");
        }

        return matchingKeys.Length == 0 ? null : _state.LoadCheckpoint(matchingKeys[0]);
    }

    private void LogEnqueued(EvaluationTelemetryStoredEvent storedEvent)
    {
        using var document = JsonDocument.Parse(storedEvent.Body);
        var root = document.RootElement;
        _infrastructure.Logger.LogInformation(
            DeliveryEnqueuedMessageTemplate,
            root.GetProperty(TelemetryEnvelopeFieldNames.EventId).GetString(),
            root.TryGetProperty(TelemetryEnvelopeFieldNames.SessionId, out var sessionId)
                ? sessionId.GetString()
                : string.Empty,
            root.TryGetProperty(TelemetryEnvelopeFieldNames.ClientOffsetMs, out var clientOffset)
                && clientOffset.ValueKind == JsonValueKind.Number
                ? clientOffset.GetInt32().ToString()
                : string.Empty,
            root.GetProperty(TelemetryEnvelopeFieldNames.Event).GetString(),
            root.GetProperty(TelemetryEnvelopeFieldNames.ParticipantId).GetString(),
            root.GetProperty(TelemetryEnvelopeFieldNames.Condition).GetString(),
            root.GetProperty(TelemetryEnvelopeFieldNames.ApplicationId).GetString(),
            root.GetProperty(TelemetryEnvelopeFieldNames.TaskId).GetString(),
            root.GetProperty(TelemetryEnvelopeFieldNames.RecordProvenance).GetString(),
            root.GetProperty(TelemetryEnvelopeFieldNames.StateVersion).GetInt32(),
            root.GetProperty(TelemetryEnvelopeFieldNames.Data).GetRawText());
    }
}
