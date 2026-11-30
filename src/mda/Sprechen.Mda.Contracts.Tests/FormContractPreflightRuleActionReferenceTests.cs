using System.Text.Json;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Preflight;
using static Sprechen.Mda.Contracts.Tests.FormContractPreflightTestData;

namespace Sprechen.Mda.Contracts.Tests;

[Collection(FormContractPreflightGraphAndValueCollection.Name)]
public sealed class FormContractPreflightRuleActionReferenceTests
{
    [Fact]
    public void Validate_WhenSpeakActionReferencesUnknownPrompt_ProducesError()
    {
        var contract = CreateValueChangedContractWithAction(
            ParseJsonElement("""{"kind":"speak","promptId":"nonExistentPrompt"}"""));

        var result = FormContractPreflight.Validate(contract);

        Assert.Contains(result.Errors, e =>
            e.Code == PreflightCodes.ErrorRefMissing
            && e.Id == "nonExistentPrompt");
    }

    [Fact]
    public void Validate_WhenCopyValueActionReferencesUnknownVariable_ProducesError()
    {
        var contract = CreateValueChangedContractWithAction(
            ParseJsonElement("""{"kind":"copyValue","fromVariableId":"unknownFrom","toVariableId":"unknownTo"}"""));

        var result = FormContractPreflight.Validate(contract);

        Assert.Contains(result.Errors, e =>
            e.Code == PreflightCodes.ErrorRefMissing
            && e.Id == "unknownFrom");
        Assert.Contains(result.Errors, e =>
            e.Code == PreflightCodes.ErrorRefMissing
            && e.Id == "unknownTo");
    }

    [Fact]
    public void Validate_WhenNavigateToFieldGroupActionReferencesUnknownGroup_ProducesError()
    {
        var contract = CreateValueChangedContractWithAction(
            ParseJsonElement("""{"kind":"navigateToFieldGroup","fieldGroupId":"nonExistentGroup"}"""));

        var result = FormContractPreflight.Validate(contract);

        Assert.Contains(result.Errors, e =>
            e.Code == PreflightCodes.ErrorRefMissing
            && e.Id == "nonExistentGroup");
    }

    [Fact]
    public void Validate_WhenFocusFieldActionReferencesUnknownField_ProducesError()
    {
        var contract = CreateValueChangedContractWithAction(
            ParseJsonElement("""{"kind":"focusField","fieldId":"nonExistentField"}"""));

        var result = FormContractPreflight.Validate(contract);

        Assert.Contains(result.Errors, e =>
            e.Code == PreflightCodes.ErrorRefMissing
            && e.Id == "nonExistentField");
    }

    [Fact]
    public void Validate_WhenClearValueActionReferencesUnknownVariable_ProducesError()
    {
        var contract = CreateValueChangedContractWithAction(
            ParseJsonElement("""{"kind":"clearValue","variableId":"nonExistentVar"}"""));

        var result = FormContractPreflight.Validate(contract);

        Assert.Contains(result.Errors, e =>
            e.Code == PreflightCodes.ErrorRefMissing
            && e.Id == "nonExistentVar");
    }

    private static FormContract CreateValueChangedContractWithAction(JsonElement action) =>
        CreateRuleContract(
            "onValueChanged",
            ParseJsonElement("""{"kind":"isSet","variableId":"name"}"""),
            action);
}
