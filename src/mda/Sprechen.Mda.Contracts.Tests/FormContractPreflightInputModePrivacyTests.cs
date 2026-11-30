using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Preflight;
using static Sprechen.Mda.Contracts.Tests.FormContractPreflightTestData;

namespace Sprechen.Mda.Contracts.Tests;

[Collection(FormContractPreflightInputModeCollection.Name)]
public sealed class FormContractPreflightInputModePrivacyTests
{
    [Theory]
    [InlineData("voice")]
    [InlineData("spelling")]
    [InlineData("digits")]
    [InlineData("literal")]
    public void Validate_WhenSecretFieldPrefersAMicrophoneMode_ReturnsPrivacyGuardrailViolation(string microphoneMode)
    {
        // Geheime Felder dürfen keinen Eingabemodus bevorzugen, der eine Mikrofonaufnahme benötigt.
        var contract = CreateStrictNameContract();
        contract.Variables[0].PrivacyClass = PrivacyClass.Secret;
        contract.Fields[0].PreferredInputModes = ["keyboard", microphoneMode];

        var result = FormContractPreflight.Validate(contract);

        Assert.False(result.Ok);
        Assert.Contains(result.Errors, issue =>
            issue.Code == PreflightCodes.ErrorPrivacyGuardrailViolation
            && issue.Id == "nameField");
    }

    [Fact]
    public void Validate_WhenSecretFieldPrefersOnlyKeyboard_IsAccepted()
    {
        var contract = CreateStrictNameContract();
        contract.Variables[0].PrivacyClass = PrivacyClass.Secret;
        contract.Fields[0].PreferredInputModes = ["keyboard"];

        var result = FormContractPreflight.Validate(contract);

        Assert.True(result.Ok);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void Validate_WhenSensitiveFieldPrefersSpellingWithOptInReadback_IsAccepted()
    {
        // Ein sensibles Feld darf Buchstabieren bevorzugen, während seine
        // Wiedergaberegel eine ausdrückliche Zustimmung verlangt.
        var contract = CreateStrictNameContract();
        contract.Variables[0].PrivacyClass = PrivacyClass.Sensitive;
        contract.Variables[0].SensitiveDataPolicy = new SensitiveDataPolicy
        {
            ReadbackPolicy = SensitiveDataPolicyDefaults.ReadbackOptInRequired
        };
        contract.Fields[0].PreferredInputModes = ["spelling", "keyboard"];

        var result = FormContractPreflight.Validate(contract);

        Assert.True(result.Ok);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void Validate_WhenSensitiveFieldPrefersSpellingWithoutReadbackOptIn_IsAccepted()
    {
        var contract = CreateStrictNameContract();
        contract.Variables[0].PrivacyClass = PrivacyClass.Sensitive;
        contract.Variables[0].SensitiveDataPolicy = new SensitiveDataPolicy
        {
            ReadbackPolicy = SensitiveDataPolicyDefaults.ReadbackNever
        };
        contract.Fields[0].PreferredInputModes = ["spelling", "keyboard"];

        var result = FormContractPreflight.Validate(contract);

        Assert.True(result.Ok);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void Validate_WhenSensitiveFieldPrefersVoice_IsAccepted()
    {
        var contract = CreateStrictNameContract();
        contract.Variables[0].PrivacyClass = PrivacyClass.Sensitive;
        contract.Fields[0].PreferredInputModes = ["voice", "keyboard"];

        var result = FormContractPreflight.Validate(contract);

        Assert.True(result.Ok);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void Validate_WhenPersonalFieldPrefersSpelling_IsAccepted()
    {
        var contract = CreateStrictNameContract();
        contract.Variables[0].PrivacyClass = PrivacyClass.Personal;
        contract.Fields[0].PreferredInputModes = ["spelling", "voice"];

        var result = FormContractPreflight.Validate(contract);

        Assert.True(result.Ok);
        Assert.Empty(result.Errors);
    }
}
