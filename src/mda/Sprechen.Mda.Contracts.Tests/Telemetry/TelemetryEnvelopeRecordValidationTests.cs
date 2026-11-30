using System.Text.Json.Nodes;
using Sprechen.Mda.Contracts.V1.Preflight;
using Sprechen.Mda.Contracts.V1.Telemetry;
using static Sprechen.Mda.Contracts.Tests.Telemetry.TelemetryEnvelopeTestData;

namespace Sprechen.Mda.Contracts.Tests.Telemetry;

public sealed class TelemetryEnvelopeRecordValidationTests
{
    private const string CanonicalReceiptTime = "2026-09-10T12:34:56.1234567+02:00";

    private readonly TelemetryEnvelopeSchemaValidator _sut = new();

    [Fact]
    public void CollectRecordRefusals_LineCarryingTheReceiptTimeTheServerMeasured_IsCanonical()
    {
        Assert.Empty(_sut.CollectRecordRefusals(CreateRecord()));
    }

    [Fact]
    public void CollectRefusals_EnvelopeCarryingAReceiptTime_RefusesThatMemberAndNothingElse()
    {
        // Die Empfangszeit misst der Server. Sender dürfen diesen Auswertungswert nicht
        // vorgeben; deshalb wird das Feld abgelehnt und nicht bloß überschrieben.
        var refusal = Assert.Single(_sut.CollectRefusals(CreateRecord()));

        Assert.Equal("/record_received_at", refusal.InstanceLocation);
        Assert.NotEmpty(refusal.Message);
    }

    [Fact]
    public void CollectRecordRefusals_LineWithoutAReceiptTime_NamesTheMissingMember()
    {
        var line = JsonNode.Parse(CreateRecord())!.AsObject();
        line.Remove(TelemetryRecordReceivedAt.MemberName);

        var refusal = Assert.Single(_sut.CollectRecordRefusals(line.ToJsonString()));

        Assert.Equal("required", refusal.Keyword);
        Assert.Contains(TelemetryRecordReceivedAt.MemberName, refusal.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("2026-09-10T12:34:56.1234567")]
    [InlineData("2026-09-10T12:34:56Z")]
    [InlineData("2026-09-10T12:34:56.1234567Z")]
    [InlineData("2026-09-10 12:34:56.1234567+02:00")]
    [InlineData("2026-09-10T12:34:56.123+02:00")]
    public void CollectRecordRefusals_ReceiptTimeWithoutAWrittenOutOffsetOrFullPrecision_NamesThatMemberAlone(
        string receiptTime)
    {
        // Bei der Berliner Herbstumstellung kommt 02:30 zweimal vor. Ein expliziter
        // UTC-Offset unterscheidet diese Zeitpunkte; das Schema verlangt zusätzlich volle Präzision.
        var line = JsonNode.Parse(CreateRecord())!.AsObject();
        line[TelemetryRecordReceivedAt.MemberName] = receiptTime;

        var refusal = Assert.Single(_sut.CollectRecordRefusals(line.ToJsonString()));

        Assert.Equal("/record_received_at", refusal.InstanceLocation);
        Assert.Equal("pattern", refusal.Keyword);
    }

    [Theory]
    [InlineData("extra", "/data/legacy_position", "unevaluatedProperties")]
    [InlineData("missing", "/data", "required")]
    [InlineData("wrong_type", "/data/navigation_index", "type")]
    public void CollectRecordRefusals_LineWithNoncanonicalData_NamesTheMemberAndTheBrokenRuleAndNothingElse(
        string corruption,
        string expectedInstanceLocation,
        string expectedKeyword)
    {
        // Gespeicherte Datensätze haben eine eigene Schemaform. Dieselben ungültigen
        // Nutzlasten müssen deshalb auch über diesen Validierungseinstieg abgelehnt werden.
        var line = JsonNode.Parse(CreateCorruptedNavigationEnvelope(corruption))!.AsObject();
        line[TelemetryRecordReceivedAt.MemberName] = CanonicalReceiptTime;

        var refusal = Assert.Single(_sut.CollectRecordRefusals(line.ToJsonString()));

        Assert.Equal(expectedInstanceLocation, refusal.InstanceLocation);
        Assert.Equal(expectedKeyword, refusal.Keyword);
    }

    [Fact]
    public void CollectRecordRefusals_LineWithAnUnknownRootMember_NamesThatMemberAndNotTheWholeEnvelope()
    {
        var line = JsonNode.Parse(CreateRecord())!.AsObject();
        line["leftover"] = "x";

        var refusal = Assert.Single(_sut.CollectRecordRefusals(line.ToJsonString()));

        Assert.Equal("/leftover", refusal.InstanceLocation);
        Assert.Equal("additionalProperties", refusal.Keyword);
    }

    [Fact]
    public void CollectRecordRefusals_LineBreakingTwoRules_NamesBothAndNotTheWholeEnvelope()
    {
        // Zwei unabhängige Fehler sollen einzeln an ihren Eigenschaften gemeldet werden.
        // Ein Fehler darf nicht dazu führen, dass sämtliche Eigenschaften als unbekannt erscheinen.
        var line = JsonNode.Parse(CreateCorruptedNavigationEnvelope("wrong_type"))!.AsObject();
        line[TelemetryRecordReceivedAt.MemberName] = CanonicalReceiptTime;
        line["leftover"] = "x";

        var refusals = _sut.CollectRecordRefusals(line.ToJsonString());

        Assert.Equal(2, refusals.Count);
        Assert.Contains(
            refusals,
            refusal => refusal.InstanceLocation == "/leftover" && refusal.Keyword == "additionalProperties");
        Assert.Contains(
            refusals,
            refusal => refusal.InstanceLocation == "/data/navigation_index" && refusal.Keyword == "type");
    }

    private static string CreateRecord()
    {
        var line = JsonNode.Parse(CreateNavigationEnvelope())!.AsObject();
        line[TelemetryRecordReceivedAt.MemberName] = CanonicalReceiptTime;
        return line.ToJsonString();
    }
}
