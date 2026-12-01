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
        var contract = CreateContractWithPrivacyAndInputModes(PrivacyClass.Secret, ["keyboard", microphoneMode]);

        var result = FormContractPreflight.Validate(contract);

        Assert.False(result.Ok);
        Assert.Contains(result.Errors, issue =>
            issue.Code == PreflightCodes.ErrorPrivacyGuardrailViolation
            && issue.Id == "nameField");
    }

    [Fact]
    public void Validate_WhenSecretFieldPrefersOnlyKeyboard_IsAccepted()
    {
        var contract = CreateContractWithPrivacyAndInputModes(PrivacyClass.Secret, ["keyboard"]);

        var result = FormContractPreflight.Validate(contract);

        Assert.True(result.Ok);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void Validate_WhenSensitiveFieldPrefersSpellingWithOptInReadback_IsAccepted()
    {
        // Ein sensibles Feld darf Buchstabieren bevorzugen, während seine
        // Wiedergaberegel eine ausdrückliche Zustimmung verlangt.
        var contract = CreateSensitiveSpellingContract(SensitiveDataPolicyDefaults.ReadbackOptInRequired);

        var result = FormContractPreflight.Validate(contract);

        Assert.True(result.Ok);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void Validate_WhenSensitiveFieldPrefersSpellingWithoutReadbackOptIn_IsAccepted()
    {
        var contract = CreateSensitiveSpellingContract(SensitiveDataPolicyDefaults.ReadbackNever);

        var result = FormContractPreflight.Validate(contract);

        Assert.True(result.Ok);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void Validate_WhenSensitiveFieldPrefersVoice_IsAccepted()
    {
        var contract = CreateContractWithPrivacyAndInputModes(PrivacyClass.Sensitive, ["voice", "keyboard"]);

        var result = FormContractPreflight.Validate(contract);

        Assert.True(result.Ok);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void Validate_WhenPersonalFieldPrefersSpelling_IsAccepted()
    {
        var contract = CreateContractWithPrivacyAndInputModes(PrivacyClass.Personal, ["spelling", "voice"]);

        var result = FormContractPreflight.Validate(contract);

        Assert.True(result.Ok);
        Assert.Empty(result.Errors);
    }

    private static FormContract CreateContractWithPrivacyAndInputModes(PrivacyClass privacyClass, List<string> inputModes)
    {
        var contract = CreateStrictNameContractWithInputModes(inputModes);
        contract.Variables[0].PrivacyClass = privacyClass;
        return contract;
    }

    private static FormContract CreateSensitiveSpellingContract(string readbackPolicy)
    {
        var contract = CreateContractWithPrivacyAndInputModes(PrivacyClass.Sensitive, ["spelling", "keyboard"]);
        contract.Variables[0].SensitiveDataPolicy = new SensitiveDataPolicy { ReadbackPolicy = readbackPolicy };
        return contract;
    }
}
