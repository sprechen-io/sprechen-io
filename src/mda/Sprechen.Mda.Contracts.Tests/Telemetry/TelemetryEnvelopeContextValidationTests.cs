using System.Text.Json.Nodes;
using Sprechen.Mda.Contracts.V1.Preflight;
using Sprechen.Mda.Contracts.V1.Telemetry;
using static Sprechen.Mda.Contracts.Tests.Telemetry.TelemetryEnvelopeTestData;

namespace Sprechen.Mda.Contracts.Tests.Telemetry;

public sealed class TelemetryEnvelopeContextValidationTests
{
    private readonly TelemetryEnvelopeSchemaValidator _sut = new();

    [Fact]
    public void CollectRefusals_EnvelopeWithAnUnknownRootMember_NamesThatMemberAndNotTheProvenanceMatrix()
    {
        var envelope = CreateTaskStartEnvelopeObject();
        envelope["leftover"] = "x";

        var refusal = Assert.Single(_sut.CollectRefusals(envelope.ToJsonString()));

        Assert.Equal("/leftover", refusal.InstanceLocation);
    }

    [Fact]
    public void CollectRefusals_TaskBoundEnvelopeWithoutSessionId_RefusesTheSessionMember()
    {
        var envelope = CreateTaskStartEnvelopeObject();
        envelope.Remove(TelemetryEnvelopeFieldNames.SessionId);

        var refusal = Assert.Single(_sut.CollectRefusals(envelope.ToJsonString()));

        Assert.Equal("required", refusal.Keyword);
        Assert.Contains(TelemetryEnvelopeFieldNames.SessionId, refusal.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void CollectRefusals_TaskBoundEnvelopeWithoutClientOffset_RefusesTheOffsetMember()
    {
        var envelope = CreateTaskStartEnvelopeObject();
        envelope.Remove(TelemetryEnvelopeFieldNames.ClientOffsetMs);

        var refusal = Assert.Single(_sut.CollectRefusals(envelope.ToJsonString()));

        Assert.Equal("required", refusal.Keyword);
        Assert.Contains(TelemetryEnvelopeFieldNames.ClientOffsetMs, refusal.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void CollectRefusals_OutsideTaskEnvelopeWithSessionId_RefusesTheSessionMember()
    {
        var envelope = CreateOutsideTaskEnvelope();
        envelope.Remove(TelemetryEnvelopeFieldNames.ClientOffsetMs);

        var refusal = Assert.Single(_sut.CollectRefusals(envelope.ToJsonString()));

        Assert.Equal($"/{TelemetryEnvelopeFieldNames.SessionId}", refusal.InstanceLocation);
    }

    [Fact]
    public void CollectRefusals_OutsideTaskEnvelopeWithClientOffset_RefusesTheOffsetMember()
    {
        var envelope = CreateOutsideTaskEnvelope();
        envelope.Remove(TelemetryEnvelopeFieldNames.SessionId);

        var refusal = Assert.Single(_sut.CollectRefusals(envelope.ToJsonString()));

        Assert.Equal($"/{TelemetryEnvelopeFieldNames.ClientOffsetMs}", refusal.InstanceLocation);
    }

    [Fact]
    public void CollectRefusals_OutsideTaskEnvelopeWithoutSessionId_Accepts()
    {
        var envelope = CreateOutsideTaskEnvelope();
        envelope.Remove(TelemetryEnvelopeFieldNames.SessionId);
        envelope.Remove(TelemetryEnvelopeFieldNames.ClientOffsetMs);

        Assert.Empty(_sut.CollectRefusals(envelope.ToJsonString()));
    }

    [Fact]
    public void CollectRefusals_EnvelopeIdentityUsesExactCanonicalBoundsAndPatterns()
    {
        Assert.Empty(_sut.CollectRefusals(
            CreateTaskStartEnvelope(participantId: new string('p', 64))));
        Assert.NotEmpty(_sut.CollectRefusals(
            CreateTaskStartEnvelope(participantId: new string('p', 65))));

        var invalidEventId = CreateTaskStartEnvelopeObject();
        invalidEventId[TelemetryEnvelopeFieldNames.EventId] = new string('G', 32);

        Assert.Contains(
            _sut.CollectRefusals(invalidEventId.ToJsonString()),
            refusal => refusal.InstanceLocation == $"/{TelemetryEnvelopeFieldNames.EventId}");
    }

    [Theory]
    [InlineData("participant", true)]
    [InlineData("demonstration", true)]
    [InlineData("operational_probe", true)]
    [InlineData("unknown", false)]
    public void CollectRefusals_RecordProvenance_UsesModeledVocabulary(
        string recordProvenance,
        bool expected)
    {
        var envelope = CreateTaskStartEnvelope(recordProvenance: recordProvenance);

        Assert.Equal(expected, _sut.CollectRefusals(envelope).Count == 0);
    }

    [Fact]
    public void CollectRefusals_UnmodeledTaskVariantMember_IsRefused()
    {
        var envelope = CreateTaskStartEnvelopeObject();
        envelope["task_variant"] = "X";

        Assert.Contains(
            _sut.CollectRefusals(envelope.ToJsonString()),
            refusal => refusal.InstanceLocation == "/task_variant");
    }

    private static JsonObject CreateOutsideTaskEnvelope()
    {
        var envelope = CreateTaskStartEnvelopeObject();
        envelope[TelemetryEnvelopeFieldNames.ApplicationId] = TelemetryEnvelopeContextDefaults.UnknownApplicationId;
        envelope[TelemetryEnvelopeFieldNames.TaskId] = TelemetryEnvelopeContextDefaults.UnknownTaskId;
        return envelope;
    }
}
