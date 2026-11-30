using System.Text.Json;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Identifiers;
using Sprechen.Mda.Contracts.V1.Preflight;
using static Sprechen.Mda.Contracts.Tests.FormContractPreflightTestData;

namespace Sprechen.Mda.Contracts.Tests.Preflight.Validators;

[Collection(FormPreflightValidatorCollection.Name)]
public sealed class FormPreflightConstraintAndRuleValidatorTests
{
    [Fact]
    public void FormConstraintValidator_AllowsValidPatternConstraint()
    {
        var contract = CreateStrictNameContract();
        contract.Constraints.Add(CreatePatternConstraint("[a-z]+"));
        var errors = new List<PreflightIssue>();
        var warnings = new List<PreflightIssue>();
        var index = new FormIdentityValidator().Validate(contract, errors);

        CreateConstraintValidator().Validate(contract.Constraints[0], "$.constraints[0]", index.VariablesById, index.FieldsById, errors, warnings);

        Assert.Empty(errors);
        Assert.Empty(warnings);
    }

    [Fact]
    public void FormConstraintValidator_ReturnsInvalidPatternError()
    {
        var contract = CreateStrictNameContract();
        contract.Constraints.Add(CreatePatternConstraint("("));
        var errors = new List<PreflightIssue>();
        var warnings = new List<PreflightIssue>();
        var index = new FormIdentityValidator().Validate(contract, errors);

        CreateConstraintValidator().Validate(contract.Constraints[0], "$.constraints[0]", index.VariablesById, index.FieldsById, errors, warnings);

        Assert.Contains(errors, issue => issue.Code == PreflightCodes.ErrorSettingsInvalid && issue.Path == "$.constraints[0].pattern");
    }

    [Fact]
    public void FormRuleExpressionValidator_AllowsKnownVariableExpression()
    {
        var contract = CreateStrictNameContract();
        var errors = new List<PreflightIssue>();
        var warnings = new List<PreflightIssue>();
        var index = new FormIdentityValidator().Validate(contract, errors);

        new FormRuleExpressionValidator().ValidateExpressionUnion(
            ParseJsonElement("""{"kind":"isSet","variableId":"name"}"""),
            "$.rules[0].when",
            index.VariablesById,
            errors,
            warnings);

        Assert.Empty(errors);
        Assert.Empty(warnings);
    }

    [Fact]
    public void FormRuleExpressionValidator_ReturnsUnknownVariableWarning()
    {
        var contract = CreateStrictNameContract();
        var errors = new List<PreflightIssue>();
        var warnings = new List<PreflightIssue>();
        var index = new FormIdentityValidator().Validate(contract, errors);

        new FormRuleExpressionValidator().ValidateExpressionUnion(
            ParseJsonElement("""{"kind":"isSet","variableId":"missing"}"""),
            "$.rules[0].when",
            index.VariablesById,
            errors,
            warnings);

        Assert.Contains(warnings, issue => issue.Code == PreflightCodes.WarnExprVarUnknown && issue.Id == "missing");
    }

    private static ConstraintDefinition CreatePatternConstraint(string pattern)
    {
        return new ConstraintDefinition
        {
            ConstraintId = "constraint.pattern",
            Kind = ConstraintKind.Pattern,
            Scope = ConstraintScope.Field,
            Target = new ConstraintTargetRef { Kind = "field", FieldId = FieldId.From("nameField") },
            Message = new LocalizedText { ["de"] = "Ungültig" },
            AdditionalProperties = new Dictionary<string, JsonElement>
            {
                ["pattern"] = ParseJsonElement(JsonSerializer.Serialize(pattern))
            }
        };
    }

    private static FormConstraintValidator CreateConstraintValidator()
    {
        return new FormConstraintValidator(new FormRuleExpressionValidator());
    }
}
