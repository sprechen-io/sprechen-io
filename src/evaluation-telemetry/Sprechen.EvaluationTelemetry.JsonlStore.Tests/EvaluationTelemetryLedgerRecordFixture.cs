using System.Text.Json;
using Sprechen.EvaluationTelemetry.Ingestion;
using Sprechen.Mda.Contracts.V1.Preflight;
using Sprechen.Mda.Contracts.V1.Telemetry;
using Xunit;

namespace Sprechen.EvaluationTelemetry.JsonlStore.Tests;

internal static class EvaluationTelemetryLedgerRecordFixture
{
    internal const string EventId = "0123456789abcdef0123456789abcdef";

    internal const string ReceiptTime = "2026-09-10T12:34:56.1234567+02:00";

    internal static readonly TelemetryEnvelopeSchemaValidator SchemaValidator = new();

    internal static EvaluationTelemetryLedgerRecordValidator CreateValidator() => new(
        SchemaValidator,
        new EvaluationTelemetryEnvelopeBuilder(SchemaValidator));

    internal static string CanonicalLine(string receiptTime = ReceiptTime)
    {
        var envelope = new EvaluationTelemetryEnvelopeBuilder(SchemaValidator).Build(CanonicalPayload(receiptTime));

        Assert.True(envelope.Accepted);
        return envelope.JsonLine;
    }

    internal static TelemetryEventPayload CanonicalPayload(string receiptTime = ReceiptTime)
    {
        return new TelemetryEventPayload
        {
            EventId = EventId,
            SessionId = "abcdef0123456789abcdef0123456789",
            ClientOffsetMs = 0,
            ParticipantId = "P001",
            Condition = "A",
            ApplicationId = "sample.checkout",
            TaskId = "T01",
            RecordProvenance = TelemetryRecordProvenances.Participant,
            Event = "task_start",
            StateVersion = 1,
            RecordReceivedAt = receiptTime,
            Data = JsonSerializer.SerializeToElement(new { canonical_transitions = Array.Empty<object>() }),
        };
    }
}
