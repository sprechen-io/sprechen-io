using System.Text.Json;
using Sprechen.Mda.Contracts.V1.Preflight;
using Sprechen.Mda.Contracts.V1.RuntimeArtifacts;
using Sprechen.Mda.Contracts.V1.Telemetry;
using static Sprechen.Mda.Contracts.Tests.Telemetry.TelemetryEnvelopeTestData;

namespace Sprechen.Mda.Contracts.Tests.Telemetry;

public sealed class TelemetryEnvelopeEventSchemaTests
{
    private readonly TelemetryEnvelopeSchemaValidator _sut = new();

    [Fact]
    public void CollectRefusals_EnvelopeNamingAnEventTheModelDoesNotDefine_RefusesTheEventAndNotItsData()
    {
        var envelope = CreateTaskStartEnvelopeObject();
        envelope[TelemetryEnvelopeFieldNames.Event] = "task_begun";

        var refusal = Assert.Single(_sut.CollectRefusals(envelope.ToJsonString()));

        Assert.Equal("/event", refusal.InstanceLocation);
        Assert.Contains("task_begun", refusal.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void CollectRefusals_EnvelopeWithoutAnEvent_RefusesTheMemberThatSelectsTheDefinition()
    {
        var envelope = CreateTaskStartEnvelopeObject();
        envelope.Remove(TelemetryEnvelopeFieldNames.Event);

        var refusal = Assert.Single(_sut.CollectRefusals(envelope.ToJsonString()));

        Assert.Equal("/event", refusal.InstanceLocation);
    }

    [Fact]
    public void EnvelopeSchema_ConstrainsAnEnvelopeThroughNothingButTheChoiceItsEventSelectsAndTheDispositionOfItsDirection()
    {
        // Der Validator prüft die durch event gewählte Variante und die zusätzlichen Regeln
        // für gesendete beziehungsweise gespeicherte Datensätze getrennt. Weitere äußere
        // Schemaschlüssel dürfen dabei nicht unbemerkt außerhalb dieser Prüfung bleiben.
        using var schema = JsonDocument.Parse(MdaEmbeddedRuntimeArtifacts.ReadAllBytes(
            "evaluationsmodell/schemas/telemetry-events.schema.json"));

        Assert.Equal(
            new[] { "$defs", "$id", "$ref", "$schema", "description", "title" },
            MemberNamesOf(schema.RootElement));

        var definitions = schema.RootElement.GetProperty("$defs");
        var sentShapeName = schema.RootElement.GetProperty("$ref").GetString()!["#/$defs/".Length..];
        var variantsName = AssertShapeStatesOnlyItsVariantsAndOneDisposition(definitions, sentShapeName);
        Assert.Equal(new[] { "description", "oneOf" }, MemberNamesOf(definitions.GetProperty(variantsName)));

        var storedShapeNames = definitions.EnumerateObject()
            .Where(definition => definition.Name != sentShapeName
                && definition.Value.TryGetProperty("allOf", out var parts)
                && parts.GetArrayLength() > 0
                && parts[0].TryGetProperty("$ref", out var reference)
                && reference.GetString() == "#/$defs/" + variantsName)
            .Select(static definition => definition.Name)
            .ToArray();

        var storedShapeName = Assert.Single(storedShapeNames);
        Assert.Equal(
            variantsName,
            AssertShapeStatesOnlyItsVariantsAndOneDisposition(definitions, storedShapeName));
    }

    [Fact]
    public void DefinedEventNames_CoverEveryModeledEventNameExactlyOnce()
    {
        Assert.Equal(
            TelemetryEventNames.All.OrderBy(static name => name, StringComparer.Ordinal),
            TelemetryEnvelopeSchemaValidator.DefinedEventNames.OrderBy(static name => name, StringComparer.Ordinal));
    }

    private static string AssertShapeStatesOnlyItsVariantsAndOneDisposition(
        JsonElement definitions,
        string shapeName)
    {
        var shape = definitions.GetProperty(shapeName);
        Assert.Equal(new[] { "allOf", "description" }, MemberNamesOf(shape));

        var parts = shape.GetProperty("allOf");
        Assert.Equal(2, parts.GetArrayLength());
        Assert.Equal(new[] { "$ref" }, MemberNamesOf(parts[0]));

        return parts[0].GetProperty("$ref").GetString()!["#/$defs/".Length..];
    }

    private static string[] MemberNamesOf(JsonElement element)
    {
        return [.. element.EnumerateObject()
            .Select(static member => member.Name)
            .Order(StringComparer.Ordinal)];
    }
}
