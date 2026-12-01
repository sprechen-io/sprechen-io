using Sprechen.EvaluationTelemetry.Ingestion;
using Sprechen.Mda.Contracts.V1.Telemetry;
using Xunit;
using static Sprechen.EvaluationTelemetry.JsonlStore.Tests.EvaluationTelemetryLedgerRecordFixture;

namespace Sprechen.EvaluationTelemetry.JsonlStore.Tests;

[Collection(nameof(EvaluationTelemetryLedgerRecordValidatorTests))]
public sealed class EvaluationTelemetryLedgerRecordReceiptTimeTests
{
    private readonly EvaluationTelemetryLedgerRecordValidator _sut = CreateValidator();

    [Fact]
    public void ReadCanonicalLine_CanonicalLine_ReadsASentLineWithoutTheReceiptTime()
    {
        var reading = _sut.ReadCanonicalLine(CanonicalLine());

        Assert.DoesNotContain(TelemetryRecordReceivedAt.MemberName, reading.SentLine, StringComparison.Ordinal);
        Assert.DoesNotContain(ReceiptTime, reading.SentLine, StringComparison.Ordinal);
        Assert.StartsWith("{\"event_id\":\"" + EventId + "\"", reading.SentLine, StringComparison.Ordinal);
    }

    [Fact]
    public void ReadCanonicalLine_TwoLinesThatDifferOnlyInTheReceiptTime_ReadTheSameSentLine()
    {
        // Der Empfangszeitpunkt wird bei jedem Versuch vom Server gemessen.
        // Stimmen die übrigen Daten überein, handelt es sich um dieselbe Zustellung.
        var first = _sut.ReadCanonicalLine(CanonicalLine());
        var second = _sut.ReadCanonicalLine(CanonicalLine("2026-12-24T18:00:00.7654321+01:00"));

        Assert.NotEqual(first.Record!.JsonLine, second.Record!.JsonLine);
        Assert.Equal(first.SentLine, second.SentLine);
    }

    [Fact]
    public void ReadCanonicalLine_LineWithAnOldReceiptTime_ReadsBackByteIdenticalAndDoesNotRemeasure()
    {
        // Beim Lesen bleibt der ursprüngliche Empfangszeitpunkt erhalten.
        // Ein neuer Zeitstempel würde die zu prüfende Archivzeile verändern.
        var line = CanonicalLine("2024-03-01T08:00:00.0000001+01:00");

        var reading = _sut.ReadCanonicalLine(line);

        Assert.Equal(string.Empty, reading.Refusal);
        Assert.Equal(line, reading.Record!.JsonLine);
        Assert.Contains("2024-03-01T08:00:00.0000001", line, StringComparison.Ordinal);
    }
}
