using System.Text.Json;
using System.Text.Json.Nodes;
using Sprechen.Mda.Contracts.V1.Preflight;
using Sprechen.Mda.Contracts.V1.Telemetry;
using static Sprechen.Mda.Contracts.Tests.Telemetry.TelemetryEnvelopeTestData;

namespace Sprechen.Mda.Contracts.Tests.Telemetry;

public sealed class TelemetryEnvelopePayloadValidationTests
{
    private readonly TelemetryEnvelopeSchemaValidator _sut = new();

    [Fact]
    public void CollectRefusals_NavigationAndErrorEnvelopes_AcceptsTheirCompleteCanonicalData()
    {
        var navigation = CreateEnvelope(
            TelemetryEventNames.NavigationChanged,
            new
            {
                current_field_id = "contactEmail",
                current_field_group_id = "contact",
                navigation_index = 1,
                navigation_total = 3,
                canonical_transitions = new[]
                {
                    new
                    {
                        canonical_class = "field_target_changed",
                        scope = "field",
                        object_id = "contactEmail",
                        resulting_state = "targeted",
                    },
                },
            });
        var error = CreateEnvelope(
            TelemetryEventNames.ValidationErrorOpened,
            new
            {
                error_code = TelemetryStudyDiagnosisCodes.Validation,
                severity = "error",
                scope = "field",
                field_id = "contactEmail",
                related_field_ids = new[] { "contactPhone" },
                trigger = TelemetryErrorTriggers.UserInput,
                canonical_transitions = Array.Empty<object>(),
            });

        Assert.Empty(_sut.CollectRefusals(navigation));
        Assert.Empty(_sut.CollectRefusals(error));
    }

    [Theory]
    [InlineData("extra")]
    [InlineData("missing")]
    [InlineData("wrong_type")]
    public void CollectRefusals_NavigationEnvelopeWithNoncanonicalData_FailsClosed(string corruption)
    {
        Assert.NotEmpty(_sut.CollectRefusals(CreateCorruptedNavigationEnvelope(corruption)));
    }

    [Theory]
    [InlineData("extra", "/data/legacy_position", "unevaluatedProperties")]
    [InlineData("missing", "/data", "required")]
    [InlineData("wrong_type", "/data/navigation_index", "type")]
    public void CollectRefusals_NavigationEnvelopeWithNoncanonicalData_NamesTheMemberAndTheBrokenRuleAndNothingElse(
        string corruption,
        string expectedInstanceLocation,
        string expectedKeyword)
    {
        var refusal = Assert.Single(_sut.CollectRefusals(CreateCorruptedNavigationEnvelope(corruption)));

        Assert.Equal(expectedInstanceLocation, refusal.InstanceLocation);
        Assert.Equal(expectedKeyword, refusal.Keyword);
        Assert.NotEmpty(refusal.Message);
    }

    [Fact]
    public void CollectRefusals_ErrorEnvelopeWithExtraData_FailsClosed()
    {
        var envelope = JsonNode.Parse(CreateEnvelope(
            TelemetryEventNames.NavigationError,
            new
            {
                error_code = TelemetryStudyDiagnosisCodes.Navigation,
                severity = "error",
                scope = "form",
                canonical_transitions = Array.Empty<object>(),
            }))!.AsObject();
        envelope[TelemetryEnvelopeFieldNames.Data]!["exception_message"] = "private detail";

        Assert.NotEmpty(_sut.CollectRefusals(envelope.ToJsonString()));
    }

    [Fact]
    public void CollectRefusals_DuplicateNestedDataMember_NamesTheMemberThatIsStatedTwice()
    {
        var valid = CreateEnvelope(
            TelemetryEventNames.FocusChange,
            new { field_id = "contactEmail", canonical_transitions = Array.Empty<object>() });
        var duplicate = valid.Replace(
            "\"field_id\":\"contactEmail\"",
            "\"field_id\":\"contactEmail\",\"field_id\":\"contactPhone\"",
            StringComparison.Ordinal);

        var refusal = Assert.Single(_sut.CollectRefusals(duplicate));
        Assert.Equal("/data/field_id", refusal.InstanceLocation);
        Assert.Equal("duplicateMember", refusal.Keyword);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("{not json")]
    [InlineData("[]")]
    [InlineData("\"an envelope\"")]
    public void CollectRefusals_UnreadableEnvelope_NamesTheReadingInsteadOfAModeledRule(string envelope)
    {
        var refusal = Assert.Single(_sut.CollectRefusals(envelope));

        Assert.Equal("$", refusal.InstanceLocation);
        Assert.Equal("json", refusal.Keyword);
        Assert.NotEmpty(refusal.Message);
    }

    [Fact]
    public void Validate_CanonicalEnvelope_PassesWithoutThrowing()
    {
        _sut.Validate(CreateTaskStartEnvelope());
    }

    [Fact]
    public void Validate_NoncanonicalEnvelope_NamesThePlaceAndTheBrokenRule()
    {
        var exception = Assert.Throws<JsonException>(
            () => _sut.Validate(CreateCorruptedNavigationEnvelope("missing")));

        Assert.Contains("/data", exception.Message, StringComparison.Ordinal);
        Assert.Contains("required", exception.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("Json.Schema.EvaluationResults", exception.Message, StringComparison.Ordinal);
    }
}
