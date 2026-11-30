using System.Text.Json;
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

        var result = FormContractPreflight.Validate(contract);

        Assert.Contains(result.Warnings, w =>
            w.Code == PreflightCodes.WarnExprVarUnknown
            && w.Id == "nonExistentVar");
    }

    [Fact]
    public void Validate_WhenNotEqualsExpressionReferencesUnknownVariable_WarnsExprVarUnknown()
    {
        var whenExpression = ParseJsonElement("""
            {"kind":"notEquals","left":{"kind":"var","variableId":"nonExistentVar"},"right":{"kind":"const","value":"x"}}
            """);

        var contract = CreateValueChangedContractWithCondition(whenExpression);

        var result = FormContractPreflight.Validate(contract);

        Assert.Contains(result.Warnings, w =>
            w.Code == PreflightCodes.WarnExprVarUnknown
            && w.Id == "nonExistentVar");
    }

    [Fact]
    public void Validate_WhenCompareExpressionReferencesUnknownVariable_WarnsExprVarUnknown()
    {
        var whenExpression = ParseJsonElement("""
            {"kind":"compare","left":{"kind":"var","variableId":"nonExistentVar"},"right":{"kind":"const","value":10},"operator":"gt"}
            """);

        var contract = CreateValueChangedContractWithCondition(whenExpression);

        var result = FormContractPreflight.Validate(contract);

        Assert.Contains(result.Warnings, w =>
            w.Code == PreflightCodes.WarnExprVarUnknown
            && w.Id == "nonExistentVar");
    }

    [Fact]
    public void Validate_WhenInExpressionReferencesUnknownVariable_WarnsExprVarUnknown()
    {
        var whenExpression = ParseJsonElement("""
            {"kind":"in","value":{"kind":"var","variableId":"nonExistentVar"},"set":[{"kind":"const","value":"a"}]}
            """);

        var contract = CreateValueChangedContractWithCondition(whenExpression);

        var result = FormContractPreflight.Validate(contract);

        Assert.Contains(result.Warnings, w =>
            w.Code == PreflightCodes.WarnExprVarUnknown
            && w.Id == "nonExistentVar");
    }

    [Fact]
    public void Validate_WhenContainsExpressionReferencesUnknownVariable_WarnsExprVarUnknown()
    {
        var whenExpression = ParseJsonElement("""
            {"kind":"contains","text":{"kind":"var","variableId":"nonExistentVar"},"substring":{"kind":"const","value":"test"}}
            """);

        var contract = CreateValueChangedContractWithCondition(whenExpression);

        var result = FormContractPreflight.Validate(contract);

        Assert.Contains(result.Warnings, w =>
            w.Code == PreflightCodes.WarnExprVarUnknown
            && w.Id == "nonExistentVar");
    }

    [Fact]
    public void Validate_WhenStartsWithExpressionReferencesUnknownVariable_WarnsExprVarUnknown()
    {
        var whenExpression = ParseJsonElement("""
            {"kind":"startsWith","text":{"kind":"var","variableId":"nonExistentVar"},"prefix":{"kind":"const","value":"pre"}}
            """);

        var contract = CreateValueChangedContractWithCondition(whenExpression);

        var result = FormContractPreflight.Validate(contract);

        Assert.Contains(result.Warnings, w =>
            w.Code == PreflightCodes.WarnExprVarUnknown
            && w.Id == "nonExistentVar");
    }

    [Fact]
    public void Validate_WhenIsEmptyExpressionReferencesUnknownVariable_WarnsExprVarUnknown()
    {
        var whenExpression = ParseJsonElement("""{"kind":"isEmpty","variableId":"nonExistentVar"}""");

        var contract = CreateValueChangedContractWithCondition(whenExpression);

        var result = FormContractPreflight.Validate(contract);

        Assert.Contains(result.Warnings, w =>
            w.Code == PreflightCodes.WarnExprVarUnknown
            && w.Id == "nonExistentVar");
    }

    [Fact]
    public void Validate_WhenIsNotEmptyExpressionReferencesUnknownVariable_WarnsExprVarUnknown()
    {
        var whenExpression = ParseJsonElement("""{"kind":"isNotEmpty","variableId":"nonExistentVar"}""");

        var contract = CreateValueChangedContractWithCondition(whenExpression);

        var result = FormContractPreflight.Validate(contract);

        Assert.Contains(result.Warnings, w =>
            w.Code == PreflightCodes.WarnExprVarUnknown
            && w.Id == "nonExistentVar");
    }

    private static FormContract CreateValueChangedContractWithCondition(JsonElement whenExpression) =>
        CreateRuleContract(
            "onValueChanged",
            whenExpression,
            ParseJsonElement("""{"kind":"setVisible","target":{"kind":"field","fieldId":"nameField"},"visible":true}"""));
}
