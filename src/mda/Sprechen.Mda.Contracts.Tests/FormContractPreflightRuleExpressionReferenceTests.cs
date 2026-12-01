using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Preflight;
using static Sprechen.Mda.Contracts.Tests.FormContractPreflightTestData;

namespace Sprechen.Mda.Contracts.Tests;

[Collection(FormContractPreflightGraphAndValueCollection.Name)]
public sealed class FormContractPreflightRuleExpressionReferenceTests
{
    [Fact]
    public void Validate_WhenRuleExpressionReferencesUnknownVariable_ReturnsWarnExprVarUnknown()
    {
        var whenExpression = ParseJsonElement("""{"kind":"isSet","variableId":"nonExistentVar"}""");

        var contract = CreateRuleContract(
            "onInit",
            whenExpression,
            ParseJsonElement("""{"kind":"setVisible","fieldId":"nameField","visible":true}"""));
        contract.StrictLocalization = true;

        AssertUnknownVariableWarning(contract);
    }

    [Fact]
    public void Validate_WhenNotEqualsExpressionReferencesUnknownVariable_WarnsExprVarUnknown()
    {
        AssertUnknownVariableWarningForValueChangedRule("""
            {"kind":"notEquals","left":{"kind":"var","variableId":"nonExistentVar"},"right":{"kind":"const","value":"x"}}
            """);
    }

    [Fact]
    public void Validate_WhenCompareExpressionReferencesUnknownVariable_WarnsExprVarUnknown()
    {
        AssertUnknownVariableWarningForValueChangedRule("""
            {"kind":"compare","left":{"kind":"var","variableId":"nonExistentVar"},"right":{"kind":"const","value":10},"operator":"gt"}
            """);
    }

    [Fact]
    public void Validate_WhenInExpressionReferencesUnknownVariable_WarnsExprVarUnknown()
    {
        AssertUnknownVariableWarningForValueChangedRule("""
            {"kind":"in","value":{"kind":"var","variableId":"nonExistentVar"},"set":[{"kind":"const","value":"a"}]}
            """);
    }

    [Fact]
    public void Validate_WhenContainsExpressionReferencesUnknownVariable_WarnsExprVarUnknown()
    {
        AssertUnknownVariableWarningForValueChangedRule("""
            {"kind":"contains","text":{"kind":"var","variableId":"nonExistentVar"},"substring":{"kind":"const","value":"test"}}
            """);
    }

    [Fact]
    public void Validate_WhenStartsWithExpressionReferencesUnknownVariable_WarnsExprVarUnknown()
    {
        AssertUnknownVariableWarningForValueChangedRule("""
            {"kind":"startsWith","text":{"kind":"var","variableId":"nonExistentVar"},"prefix":{"kind":"const","value":"pre"}}
            """);
    }

    [Fact]
    public void Validate_WhenIsEmptyExpressionReferencesUnknownVariable_WarnsExprVarUnknown()
    {
        AssertUnknownVariableWarningForValueChangedRule("""{"kind":"isEmpty","variableId":"nonExistentVar"}""");
    }

    [Fact]
    public void Validate_WhenIsNotEmptyExpressionReferencesUnknownVariable_WarnsExprVarUnknown()
    {
        AssertUnknownVariableWarningForValueChangedRule("""{"kind":"isNotEmpty","variableId":"nonExistentVar"}""");
    }

    private static void AssertUnknownVariableWarningForValueChangedRule(string expressionJson)
    {
        var contract = CreateRuleContract(
            "onValueChanged",
            ParseJsonElement(expressionJson),
            ParseJsonElement("""{"kind":"setVisible","target":{"kind":"field","fieldId":"nameField"},"visible":true}"""));

        AssertUnknownVariableWarning(contract);
    }

    private static void AssertUnknownVariableWarning(FormContract contract)
    {
        var result = FormContractPreflight.Validate(contract);

        Assert.Contains(result.Warnings, w =>
            w.Code == PreflightCodes.WarnExprVarUnknown
            && w.Id == "nonExistentVar");
    }
}
