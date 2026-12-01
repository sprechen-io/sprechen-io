using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Identifiers;
using Sprechen.Mda.Contracts.V1.Preflight;
using static Sprechen.Mda.Contracts.Tests.FormContractPreflightTestData;

namespace Sprechen.Mda.Contracts.Tests;

public sealed class FormContractPreflightConstraintScopeTests
{
    [Fact]
    public void Validate_WhenConstraintScopeUnsupported_ReturnsFeatureNotSupportedError()
    {
        // Das unbekannte JSON-Token wird als ConstraintScope.Unknown deserialisiert.
        // Die Vorprüfung soll es als Fehler melden, ohne die Deserialisierung abzubrechen.
        const string constraintJson = """
            {
                "constraintId": "requiredName",
                "target": { "kind": "field", "fieldId": "nameField" },
                "severity": "error",
                "code": "form.required",
                "message": { "de": "Name ist erforderlich." },
                "kind": "required",
                "scope": "groupOnly"
            }
            """;

        var deserialized = DeserializeConstraint(constraintJson);
        Assert.Equal(ConstraintScope.Unknown, deserialized.Scope);

        var contract = CreateStrictNameContract();
        contract.Constraints = [deserialized];

        var result = FormContractPreflight.Validate(contract);

        Assert.False(result.Ok);
        Assert.Contains(result.Errors, issue =>
            issue.Code == PreflightCodes.ErrorFeatureNotSupported
            && issue.Path == "$.constraints[0].scope");
    }

    [Fact]
    public void Validate_WhenConstraintScopeCrossGroup_IsAccepted()
    {
        var contract = CreateStrictNameContract();
        contract.Constraints =
        [
            new ConstraintDefinition
            {
                ConstraintId = "requiredName",
                Target = new ConstraintTargetRef { Kind = "field", FieldId = FieldId.From("nameField") },
                Severity = ConstraintSeverity.Error,
                Code = "form.required",
                Message = new LocalizedText { ["de"] = "Name ist erforderlich." },
                Kind = ConstraintKind.Required,
                Scope = ConstraintScope.CrossGroup
            }
        ];

        var result = FormContractPreflight.Validate(contract);

        Assert.True(result.Ok);
        Assert.Empty(result.Errors);
    }
}
