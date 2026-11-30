using System.Text.Json;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Identifiers;
using Sprechen.Mda.Contracts.V1.Preflight;
using static Sprechen.Mda.Contracts.Tests.FormContractPreflightTestData;

namespace Sprechen.Mda.Contracts.Tests;

[Collection(FormContractPreflightGraphAndValueCollection.Name)]
public sealed class FormContractPreflightConstraintPatternTests
{
    [Fact]
    public void Validate_WhenTopLevelPatternRegexInvalid_EmitsSettingsInvalid()
    {
        var contract = CreateValueTypeContract(
            """{"kind":"string","minLength":1,"maxLength":100}""");

        contract.Constraints =
        [
            new ConstraintDefinition
            {
                ConstraintId = "invalid-pattern",
                Target = new ConstraintTargetRef { Kind = "field", FieldId = FieldId.From("f1") },
                Severity = ConstraintSeverity.Error,
                Code = "E_PATTERN_INVALID",
                Message = new LocalizedText { ["de"] = "Ungueltiges Muster." },
                Kind = ConstraintKind.Pattern,
                AdditionalProperties = new Dictionary<string, JsonElement>(StringComparer.Ordinal)
                {
                    ["pattern"] = ParseJsonElement("\"(\"")
                }
            }
        ];

        var result = FormContractPreflight.Validate(contract);

        Assert.Contains(result.Errors, e =>
            e.Code == PreflightCodes.ErrorSettingsInvalid
            && e.Path == "$.constraints[0].pattern"
            && e.Id == "invalid-pattern");
    }

    [Fact]
    public void Validate_WhenVariableInvariantPatternRegexInvalid_EmitsSettingsInvalid()
    {
        var contract = CreateValueTypeContract(
            """{"kind":"string","minLength":1,"maxLength":100}""");

        contract.Variables[0].InvariantConstraints =
        [
            ParseJsonElement(
                """
                {
                  "constraintId": "invalid-variable-pattern",
                  "target": { "kind": "variable", "variableId": "v1" },
                  "severity": "error",
                  "code": "E_PATTERN_INVALID",
                  "message": { "de": "Ungueltiges Muster." },
                  "kind": "pattern",
                  "pattern": "("
                }
                """)
        ];

        var result = FormContractPreflight.Validate(contract);

        Assert.Contains(result.Errors, e =>
            e.Code == PreflightCodes.ErrorSettingsInvalid
            && e.Path == "$.variables[0].invariantConstraints[0].pattern"
            && e.Id == "invalid-variable-pattern");
    }
}
