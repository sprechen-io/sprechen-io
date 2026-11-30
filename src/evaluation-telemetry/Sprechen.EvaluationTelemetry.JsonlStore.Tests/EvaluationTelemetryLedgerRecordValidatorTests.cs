using Sprechen.EvaluationTelemetry.Ingestion;
using Xunit;
using static Sprechen.EvaluationTelemetry.JsonlStore.Tests.EvaluationTelemetryLedgerRecordFixture;

namespace Sprechen.EvaluationTelemetry.JsonlStore.Tests;

[Collection(nameof(EvaluationTelemetryLedgerRecordValidatorTests))]
public sealed class EvaluationTelemetryLedgerRecordValidatorTests
{
    private readonly EvaluationTelemetryLedgerRecordValidator _sut = CreateValidator();

    [Fact]
    public void ReadCanonicalLine_CanonicalLine_ReadsTheRecordAndRefusesNothing()
    {
        var reading = _sut.ReadCanonicalLine(CanonicalLine());

        Assert.Equal(string.Empty, reading.Refusal);
        Assert.NotNull(reading.Record);
        Assert.Equal(EventId, reading.Record!.EventId);
        Assert.Equal("P001", reading.Record.ParticipantId);
        Assert.Equal("T01", reading.Record.TaskId);
        Assert.Equal("A", reading.Record.Condition);
    }

    [Fact]
    public void ReadCanonicalLine_LineWithALineBreak_NamesTheLineRuleAndTheIndex()
    {
        var line = CanonicalLine();
        var broken = line[..10] + "\n" + line[10..];

        var reading = _sut.ReadCanonicalLine(broken);

        Assert.Null(reading.Record);
        Assert.Equal("$ line: The evaluation telemetry ledger line carries a line break at index 10.", reading.Refusal);
    }

    [Fact]
    public void ReadCanonicalLine_CarriageReturn_IsRefusedByTheSameLineRule()
    {
        var reading = _sut.ReadCanonicalLine(CanonicalLine() + "\r");

        Assert.Null(reading.Record);
        Assert.StartsWith("$ line: ", reading.Refusal, StringComparison.Ordinal);
    }

    [Fact]
    public void ReadCanonicalLine_NoncanonicalSerializationOfACanonicalEnvelope_NamesTheSerializationRule()
    {
        var line = CanonicalLine();
        var spaced = line.Replace("{\"event_id\":", "{\"event_id\": ", StringComparison.Ordinal);
        Assert.Empty(SchemaValidator.DescribeRecordRefusal(spaced));

        var reading = _sut.ReadCanonicalLine(spaced);

        Assert.Null(reading.Record);
        Assert.Equal(
            "$ serialization: The evaluation telemetry ledger line differs from the canonical serialization "
                + "of what it carries at index 12.",
            reading.Refusal);
    }

    [Fact]
    public void ReadCanonicalLine_EveryWayALineCanBeRefused_NamesADistinctReason()
    {
        var canonical = CanonicalLine();
        string[] refusedLines =
        [
            canonical[..10] + "\n" + canonical[10..],
            string.Empty,
            "{not-json}",
            "null",
            canonical.Replace("\"state_version\":1", "\"state_version\":\"1\"", StringComparison.Ordinal),
            canonical.Replace("{\"event_id\":", "{\"event_id\": ", StringComparison.Ordinal),
            canonical.Replace("\"state_version\":1", "\"state_version\":999999999999", StringComparison.Ordinal),
        ];

        var refusals = refusedLines.Select(line => _sut.ReadCanonicalLine(line).Refusal).ToArray();

        Assert.All(refusals, refusal => Assert.NotEqual(string.Empty, refusal));
        Assert.Equal(refusedLines.Length, refusals.Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public void ReadCanonicalLine_NullLine_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => _sut.ReadCanonicalLine(null!));
    }
}
