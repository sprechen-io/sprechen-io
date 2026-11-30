using System.Text.Json;
using Sprechen.Mda.Contracts.V1.Preflight;
using static Sprechen.Mda.Contracts.Tests.FormContractPreflightTestData;

namespace Sprechen.Mda.Contracts.Tests.Preflight.Validators;

[Collection(FormPreflightValidatorCollection.Name)]
public sealed class FormPreflightConstraintAndRuleValidatorTests
{
    [Fact]
    public void FormConstraintValidator_AllowsValidPatternConstraint()
    {
        var (errors, warnings) = ValidatePatternConstraint("[a-z]+");

        Assert.Empty(errors);
        Assert.Empty(warnings);
    }

    [Fact]
    public void FormConstraintValidator_ReturnsInvalidPatternError()
    {
        var (errors, _) = ValidatePatternConstraint("(");

        Assert.Contains(errors, issue => issue.Code == PreflightCodes.ErrorSettingsInvalid && issue.Path == "$.constraints[0].pattern");
    }

    [Fact]
    public void FormRuleExpressionValidator_AllowsKnownVariableExpression()
    {
        var (errors, warnings) = ValidateRuleExpression(ParseJsonElement("""{"kind":"isSet","variableId":"name"}"""));

        Assert.Empty(errors);
        Assert.Empty(warnings);
    }

    [Fact]
    public void FormRuleExpressionValidator_ReturnsUnknownVariableWarning()
    {
        var (_, warnings) = ValidateRuleExpression(ParseJsonElement("""{"kind":"isSet","variableId":"missing"}"""));

        Assert.Contains(warnings, issue => issue.Code == PreflightCodes.WarnExprVarUnknown && issue.Id == "missing");
    }

    private static (List<PreflightIssue> Errors, List<PreflightIssue> Warnings) ValidateRuleExpression(JsonElement expression)
    {
        var contract = CreateStrictNameContract();
        var errors = new List<PreflightIssue>();
        var warnings = new List<PreflightIssue>();
        var index = new FormIdentityValidator().Validate(contract, errors);

        new FormRuleExpressionValidator().ValidateExpressionUnion(
            expression,
            "$.rules[0].when",
            index.VariablesById,
            errors,
            warnings);

        return (errors, warnings);
    }

    private static (List<PreflightIssue> Errors, List<PreflightIssue> Warnings) ValidatePatternConstraint(string pattern)
    {
        var contract = CreateStrictNameContract();
        contract.Constraints.Add(CreateNamePatternConstraint(pattern, "Ungültig"));
        var errors = new List<PreflightIssue>();
        var warnings = new List<PreflightIssue>();
        var index = new FormIdentityValidator().Validate(contract, errors);

        new FormConstraintValidator(new FormRuleExpressionValidator()).Validate(
            contract.Constraints[0], "$.constraints[0]", index.VariablesById, index.FieldsById, errors, warnings);

        return (errors, warnings);
    }
}
