using System.Text.Json;
using Sprechen.Mda.Contracts.V1.Telemetry;
using Xunit;

namespace Sprechen.Mda.Contracts.Tests.Telemetry;

public sealed class CanonicalTransitionProjectionTableTests
{
    [Fact]
    public void ToProjectionPayload_UsesOrdinalKeysAndOverwritesValuesInPlace()
    {
        using var document = JsonDocument.Parse("""
            {
                "field_id": "first",
                "canonical_transitions": ["old"],
                "FIELD_ID": "upper",
                "field_id": "last",
                "CANONICAL_TRANSITIONS": [],
                "canonical_transitions": ["newer"]
            }
            """);
        var field = new TelemetryCanonicalTransition(
            TelemetryCanonicalClasses.FieldTargetChanged,
            TelemetryTransitionScopes.Field,
            "contactEmail",
            TelemetryResultingStates.Targeted);
        var group = new TelemetryCanonicalTransition(
            TelemetryCanonicalClasses.FieldGroupTargetChanged,
            TelemetryTransitionScopes.FieldGroup,
            "contact",
            TelemetryResultingStates.Targeted);
        var recorded = new[] { field, group };

        var payload = TelemetryCanonicalTransitionProjection.ToProjectionPayload(document.RootElement, recorded);

        Assert.Equal(["field_id", "canonical_transitions", "FIELD_ID", "CANONICAL_TRANSITIONS"], payload.Keys);
        Assert.Equal("last", payload["field_id"]);
        Assert.Equal("upper", payload["FIELD_ID"]);
        Assert.Equal(JsonValueKind.Array, Assert.IsType<JsonElement>(payload["CANONICAL_TRANSITIONS"]).ValueKind);
        var transitions = Assert.IsType<object[]>(payload["canonical_transitions"]);
        Assert.Collection(transitions, item => Assert.Same(field, item), item => Assert.Same(group, item));
    }

    [Fact]
    public void ToProjectionPayload_ConvertsScalarsAndRetainsOtherJsonElements()
    {
        using var document = JsonDocument.Parse("""
            {
                "true": true, "false": false, "null": null,
                "min": -2147483648, "max": 2147483647, "wide": 2147483648,
                "fraction": 1.5, "exponent": 1e0, "object": {"member": 1}, "array": [2]
            }
            """);

        var payload = TelemetryCanonicalTransitionProjection.ToProjectionPayload(document.RootElement, []);

        Assert.True(Assert.IsType<bool>(payload["true"]));
        Assert.False(Assert.IsType<bool>(payload["false"]));
        Assert.Null(payload["null"]);
        Assert.Equal(int.MinValue, Assert.IsType<int>(payload["min"]));
        Assert.Equal(int.MaxValue, Assert.IsType<int>(payload["max"]));
        Assert.Equal("2147483648", Assert.IsType<JsonElement>(payload["wide"]).GetRawText());
        Assert.Equal("1.5", Assert.IsType<JsonElement>(payload["fraction"]).GetRawText());
        Assert.Equal("1e0", Assert.IsType<JsonElement>(payload["exponent"]).GetRawText());
        var nested = Assert.IsType<JsonElement>(payload["object"]);
        Assert.Equal(1, nested.GetProperty("member").GetInt32());
        Assert.Equal(2, Assert.IsType<JsonElement>(payload["array"])[0].GetInt32());
        Assert.Empty(Assert.IsType<object[]>(payload["canonical_transitions"]));
        Assert.Equal("canonical_transitions", payload.Keys.Last());

        document.Dispose();

        Assert.Throws<ObjectDisposedException>(() => nested.GetRawText());
    }

    [Fact]
    public void DeduplicationKey_CountsAReturnToTheSameTargetOnlyAtAHigherStateVersion()
    {
        var transition = new TelemetryCanonicalTransition(
            TelemetryCanonicalClasses.FieldTargetChanged,
            TelemetryTransitionScopes.Field,
            "contactEmail",
            TelemetryResultingStates.Targeted);

        string Key(int stateVersion) => TelemetryCanonicalTransition.BuildDeduplicationKey(
            "P001", "study.umfrage", "B", "T03", stateVersion, transition);

        // Dasselbe Ziel innerhalb einer Zustandsversion zählt nur einmal. Die Versionen
        // sind hier vorgegeben; der Test belegt die Deduplizierung.
        Assert.Equal(1, TelemetryCanonicalTransitionProjection.CountDeduplicated([Key(4), Key(4)]));

        // Nach einem Zustandswechsel zählt die Rückkehr zum selben Ziel als weiterer Schritt.
        Assert.Equal(2, TelemetryCanonicalTransitionProjection.CountDeduplicated([Key(4), Key(5)]));
    }

    [Fact]
    public void DeduplicationKey_JoinsTheNineMembersInTheSpecifiedOrder()
    {
        var key = TelemetryCanonicalTransition.BuildDeduplicationKey(
            participantId: "member-participant",
            applicationId: "member-application",
            condition: "member-condition",
            taskId: "member-task",
            stateVersion: 7,
            transition: new TelemetryCanonicalTransition(
                TelemetryCanonicalClasses.FieldTargetChanged,
                TelemetryTransitionScopes.Field,
                "member-object",
                TelemetryResultingStates.Targeted));

        Assert.Equal(
            [
                "member-participant",
                "member-application",
                "member-condition",
                "member-task",
                "7",
                TelemetryCanonicalClasses.FieldTargetChanged,
                TelemetryTransitionScopes.Field,
                "member-object",
                TelemetryResultingStates.Targeted,
            ],
            key.Split('\u001F'));
    }

    [Fact]
    public void DeduplicationKey_SeparatesTransitionsThatDifferInAnySingleMember()
    {
        var baseline = new TelemetryCanonicalTransition(
            TelemetryCanonicalClasses.FieldTargetChanged,
            TelemetryTransitionScopes.Field,
            "contactEmail",
            TelemetryResultingStates.Targeted);

        string Key(
            string participantId = "P001",
            string applicationId = "study.umfrage",
            string condition = "B",
            string taskId = "T03",
            int stateVersion = 4,
            TelemetryCanonicalTransition? transition = null)
            => TelemetryCanonicalTransition.BuildDeduplicationKey(
                participantId, applicationId, condition, taskId, stateVersion, transition ?? baseline);

        var keys = new[]
        {
            Key(),
            Key(participantId: "P002"),
            Key(applicationId: "sample.simple"),
            Key(condition: "A"),
            Key(taskId: "T04"),
            Key(stateVersion: 5),
            Key(transition: baseline with { CanonicalClass = TelemetryCanonicalClasses.FieldCompletionChanged }),
            Key(transition: baseline with { Scope = TelemetryTransitionScopes.FieldGroup }),
            Key(transition: baseline with { ObjectId = "contactPhone" }),
            Key(transition: baseline with { ResultingState = TelemetryResultingStates.Complete }),
        };

        Assert.Equal(keys.Length, TelemetryCanonicalTransitionProjection.CountDeduplicated(keys));
    }
}
