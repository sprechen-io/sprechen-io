using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Preflight;
using static Sprechen.Mda.Contracts.Tests.FormContractPreflightTestData;

namespace Sprechen.Mda.Contracts.Tests;

[CollectionDefinition(Name)]
public sealed class FormContractPreflightBindingAndPrivacyCollection
{
    public const string Name = "Form contract binding and privacy preflight";
}

[Collection(FormContractPreflightBindingAndPrivacyCollection.Name)]
public sealed class FormContractPreflightSensitivityTests
{
    [Fact]
    public void Validate_WhenUnknownPrivacyClassIsPresent_ReturnsPrivacyGuardrailViolation()
    {
        var contract = CreateStrictNameBindingContract(PrivacyClass.Unknown);

        var result = FormContractPreflight.Validate(contract);

        Assert.False(result.Ok);
        Assert.Contains(result.Errors, issue =>
            issue.Code == PreflightCodes.ErrorPrivacyGuardrailViolation
            && issue.Id == "name"
            && issue.Path == "$.variables[*].privacyClass");
    }

    [Fact]
    public void Validate_WhenSecretVariableAllowsVoiceInput_ReturnsPrivacyGuardrailViolation()
    {
        var contract = CreateStrictSecretPinBindingContract("""{"kind":"string","formatHint":"pin"}""");
        contract.Fields[0].CodeStyle = true;
        contract.Variables[0].SensitiveDataPolicy = new SensitiveDataPolicy
        {
            VoiceInputPolicy = "recommended"
        };

        var result = FormContractPreflight.Validate(contract);

        Assert.False(result.Ok);
        Assert.Contains(result.Errors, issue =>
            issue.Code == PreflightCodes.ErrorPrivacyGuardrailViolation
            && issue.Id == "pin"
            && issue.Path == "$.variables[*].sensitiveDataPolicy.voiceInputPolicy");
    }

    [Fact]
    public void Validate_WhenSensitiveVariableRequiresAlwaysReadback_ReturnsPrivacyGuardrailViolation()
    {
        var contract = CreateStrictBindingContract(
            variableId: "iban",
            fieldId: "ibanField",
            privacyClass: PrivacyClass.Sensitive);
        SetConfirmationStyle(contract.Fields[0], "default");
        contract.Variables[0].SensitiveDataPolicy = new SensitiveDataPolicy
        {
            ReadbackPolicy = SensitiveDataPolicyDefaults.ReadbackAlways
        };

        var result = FormContractPreflight.Validate(contract);

        Assert.False(result.Ok);
        Assert.Contains(result.Errors, issue =>
            issue.Code == PreflightCodes.ErrorPrivacyGuardrailViolation
            && issue.Id == "iban"
            && issue.Path == "$.variables[*].sensitiveDataPolicy.readbackPolicy");
    }

    [Fact]
    public void Validate_WhenSecretVariableWithholdsSpeech_IsAccepted()
    {
        // Für geheime Daten ist die Kombination aus verbotener Spracheingabe
        // und ausgeschlossener Wiedergabe zulässig.
        var contract = CreateStrictSecretPinBindingContract();
        SetConfirmationStyle(contract.Fields[0], "default");
        contract.Variables[0].SensitiveDataPolicy = new SensitiveDataPolicy
        {
            VoiceInputPolicy = SensitiveDataPolicyDefaults.VoiceInputForbidden,
            ReadbackPolicy = SensitiveDataPolicyDefaults.ReadbackNever
        };

        var result = FormContractPreflight.Validate(contract);

        Assert.True(result.Ok);
    }

    [Fact]
    public void Validate_WhenMultiplePrivacyViolationsExist_ReportsThemInDeterministicContractOrder()
    {
        // Zwei fehlerhafte Variablen und ein unzulässiger Bestätigungsstil
        // müssen bei jedem Lauf in derselben vorgegebenen Reihenfolge gemeldet werden.
        var contract = CreateStrictBindingContract(
            variableId: "first",
            fieldId: "firstField",
            privacyClass: PrivacyClass.Secret);
        contract.Variables[0].SensitiveDataPolicy = new SensitiveDataPolicy
        {
            VoiceInputPolicy = SensitiveDataPolicyDefaults.VoiceInputRecommended
        };
        SetConfirmationStyle(contract.Fields[0], "repeatBack");
        var secondVariable = CreateVariable("second", "second");
        secondVariable.PrivacyClass = PrivacyClass.Secret;
        secondVariable.SensitiveDataPolicy = new SensitiveDataPolicy
        {
            VoiceInputPolicy = SensitiveDataPolicyDefaults.VoiceInputOptional
        };
        AddBoundField(contract, "secondField", "Zweitfeld", secondVariable);

        var first = FormContractPreflight.Validate(contract);
        var second = FormContractPreflight.Validate(contract);

        Assert.False(first.Ok);
        Assert.Equal(
            first.Errors.Select(issue => (issue.Code, issue.Id, issue.Path)).ToArray(),
            second.Errors.Select(issue => (issue.Code, issue.Id, issue.Path)).ToArray());
        Assert.Equal(
            [
                (PreflightCodes.ErrorPrivacyGuardrailViolation, "first", "$.variables[*].sensitiveDataPolicy.voiceInputPolicy"),
                (PreflightCodes.ErrorPrivacyGuardrailViolation, "firstField", "$.fields[*].projections.voice.confirmationStyle"),
                (PreflightCodes.ErrorPrivacyGuardrailViolation, "second", "$.variables[*].sensitiveDataPolicy.voiceInputPolicy")
            ],
            first.Errors.Select(issue => (issue.Code, issue.Id, issue.Path)).ToArray());
    }
}
