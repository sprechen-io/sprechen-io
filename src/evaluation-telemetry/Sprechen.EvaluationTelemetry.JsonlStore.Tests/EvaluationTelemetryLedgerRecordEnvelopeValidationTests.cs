using Sprechen.EvaluationTelemetry.Ingestion;
using Sprechen.Mda.Contracts.V1.Telemetry;
using Xunit;
using static Sprechen.EvaluationTelemetry.JsonlStore.Tests.EvaluationTelemetryLedgerRecordFixture;

namespace Sprechen.EvaluationTelemetry.JsonlStore.Tests;

[Collection(nameof(EvaluationTelemetryLedgerRecordValidatorTests))]
public sealed class EvaluationTelemetryLedgerRecordEnvelopeValidationTests
{
    private readonly EvaluationTelemetryLedgerRecordValidator _sut = CreateValidator();

    [Fact]
    public void ReadCanonicalLine_EmptyLine_IsRefusedByTheModelReading()
    {
        var reading = _sut.ReadCanonicalLine(string.Empty);

        Assert.Null(reading.Record);
        Assert.Equal("$ json: The evaluation telemetry envelope carries no text.", reading.Refusal);
    }

    [Fact]
    public void ReadCanonicalLine_UnreadableJson_NamesTheJsonRule()
    {
        var reading = _sut.ReadCanonicalLine("{not-json}");

        Assert.Null(reading.Record);
        Assert.StartsWith("$ json: ", reading.Refusal, StringComparison.Ordinal);
    }

    [Fact]
    public void ReadCanonicalLine_JsonNullLiteral_IsRefusedByTheModelAndNotByTheDeserializer()
    {

        var reading = _sut.ReadCanonicalLine("null");

        Assert.Null(reading.Record);
        Assert.StartsWith("$ json: ", reading.Refusal, StringComparison.Ordinal);
        Assert.Contains("not an object", reading.Refusal, StringComparison.Ordinal);
    }

    [Fact]
    public void ReadCanonicalLine_BrokenModeledRule_NamesTheMemberAndTheRule()
    {
        var reading = _sut.ReadCanonicalLine(
            CanonicalLine().Replace("\"state_version\":1", "\"state_version\":\"1\"", StringComparison.Ordinal));

        Assert.Null(reading.Record);
        Assert.StartsWith("/state_version type: ", reading.Refusal, StringComparison.Ordinal);
    }

    [Fact]
    public void ReadCanonicalLine_LineWithoutTheServersReceiptTime_IsRefusedByTheModelAtTheMember()
    {
        // Gespeicherte Zeilen brauchen den vom Server gemessenen Empfangszeitpunkt.
        // Ohne ihn darf die Zeile nicht als kanonischer Datensatz wiederhergestellt werden.
        var line = EvaluationTelemetryEnvelopeBuilder.SerializeWithoutRecordReceivedAt(CanonicalPayload());

        var reading = _sut.ReadCanonicalLine(line);

        Assert.Null(reading.Record);
        Assert.Contains(TelemetryRecordReceivedAt.MemberName, reading.Refusal, StringComparison.Ordinal);
    }

    [Fact]
    public void ReadCanonicalLine_ModelAcceptsAndThisServerRefuses_NamesTheCodeOfTheRuleThatRefusedIt()
    {
        // Die zusätzliche Übergangsprüfung lehnt einen aufgezeichneten Übergang für task_start ab,
        // auch wenn die Zeile die Schemaprüfung besteht.
        var line = CanonicalLine().Replace(
            "\"canonical_transitions\":[]",
            "\"canonical_transitions\":[{\"canonical_class\":\"field_target_changed\",\"scope\":\"field\""
                + ",\"object_id\":\"f1\",\"resulting_state\":\"targeted\"}]",
            StringComparison.Ordinal);
        Assert.Empty(SchemaValidator.DescribeRecordRefusal(line));

        var reading = _sut.ReadCanonicalLine(line);

        Assert.Null(reading.Record);
        Assert.Equal(
            "$ payload: The evaluation telemetry ledger line is canonical for the model and refused by "
                + "'telemetry.canonical_transitions.unprojected'.",
            reading.Refusal);
    }

    [Fact]
    public void ReadCanonicalLine_ValueBeyondTheReadersRange_IsRefusedByTheModelAtTheMember()
    {

        var line = CanonicalLine().Replace(
            "\"state_version\":1",
            "\"state_version\":999999999999",
            StringComparison.Ordinal);

        var reading = _sut.ReadCanonicalLine(line);

        Assert.Null(reading.Record);
        Assert.Contains("/state_version", reading.Refusal, StringComparison.Ordinal);
        Assert.Contains("maximum", reading.Refusal, StringComparison.Ordinal);
    }
}
