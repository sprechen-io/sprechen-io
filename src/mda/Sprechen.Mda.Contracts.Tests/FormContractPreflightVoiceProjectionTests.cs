using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.FormVoice;
using Sprechen.Mda.Contracts.V1.Preflight;
using static Sprechen.Mda.Contracts.Tests.FormContractPreflightTestData;

namespace Sprechen.Mda.Contracts.Tests;

[Collection(FormContractPreflightBindingAndPrivacyCollection.Name)]
public sealed class FormContractPreflightVoiceProjectionTests
{
    [Fact]
    public void Validate_WhenSensitiveFieldUsesSpellOutConfirmationStyle_ReturnsPrivacyGuardrailViolation()
    {
        var contract = CreateStrictBindingContract(
            variableId: "iban",
            fieldId: "ibanField",
            valueTypeJson: """{"kind":"string","formatHint":"iban"}""");
        contract.Fields[0].CodeStyle = true;
        contract.Variables[0].PrivacyClass = PrivacyClass.Sensitive;
        SetConfirmationStyle(contract.Fields[0], "spellOut");

        var result = FormContractPreflight.Validate(contract);

        Assert.False(result.Ok);
        Assert.Contains(result.Errors, issue =>
            issue.Code == PreflightCodes.ErrorPrivacyGuardrailViolation
            && issue.Id == "ibanField"
            && issue.Path == "$.fields[*].projections.voice.confirmationStyle");
    }

    [Fact]
    public void Validate_WhenVoiceHintsSpeechRateIsOutOfRange_ReturnsSettingsInvalid()
    {
        var contract = CreateStrictBindingContract(
            variableId: "name",
            fieldId: "nameField",
            valueTypeJson: """{"kind":"string","formatHint":"text"}""");
        contract.Projections = new ContractProjections
        {
            Voice = new VoiceProjection
            {
                FormVoiceProfile = new FormVoiceProfile { SpeechRate = 3.0 }
            }
        };

        var result = FormContractPreflight.Validate(contract);

        Assert.False(result.Ok);
        Assert.Contains(result.Errors, issue =>
            issue.Code == PreflightCodes.ErrorSettingsInvalid
            && issue.Path == "$.projections.voice.formVoiceProfile.speechRate");
    }

    [Theory]
    [InlineData("public", true)]
    [InlineData("personal", true)]
    [InlineData("sensitive", false)]
    [InlineData("secret", false)]
    public void Validate_RepeatBackConfirmationStyle_AcceptsOnlyPublicAndPersonal(string privacyClassToken, bool expectedOk)
    {
        Assert.True(PrivacyClassExtensions.TryFromWireToken(privacyClassToken, out var privacyClass));
        var contract = CreateStrictBindingContract(
            variableId: "name",
            fieldId: "nameField",
            valueTypeJson: """{"kind":"string"}""");
        contract.Variables[0].PrivacyClass = privacyClass;
        SetConfirmationStyle(contract.Fields[0], "repeatBack");

        var result = FormContractPreflight.Validate(contract);

        Assert.Equal(expectedOk, result.Ok);
    }

    [Theory]
    [InlineData("public")]
    [InlineData("personal")]
    public void Validate_SpellOutConfirmationStyle_AcceptsPublicAndPersonal(string privacyClassToken)
    {
        Assert.True(PrivacyClassExtensions.TryFromWireToken(privacyClassToken, out var privacyClass));
        var contract = CreateStrictBindingContract(
            variableId: "name",
            fieldId: "nameField",
            valueTypeJson: """{"kind":"string"}""");
        contract.Variables[0].PrivacyClass = privacyClass;
        SetConfirmationStyle(contract.Fields[0], "spellOut");

        var result = FormContractPreflight.Validate(contract);

        Assert.True(result.Ok);
    }

    [Fact]
    public void Validate_WhenSecretFieldUsesSpellOutConfirmationStyle_ReturnsPrivacyGuardrailViolation()
    {
        var contract = CreateStrictBindingContract(
            variableId: "pin",
            fieldId: "pinField",
            valueTypeJson: """{"kind":"string"}""");
        contract.Variables[0].PrivacyClass = PrivacyClass.Secret;
        SetConfirmationStyle(contract.Fields[0], "spellOut");

        var result = FormContractPreflight.Validate(contract);

        Assert.False(result.Ok);
        Assert.Contains(result.Errors, issue =>
            issue.Code == PreflightCodes.ErrorPrivacyGuardrailViolation
            && issue.Id == "pinField"
            && issue.Path == "$.fields[*].projections.voice.confirmationStyle");
    }

    [Theory]
    [InlineData("public")]
    [InlineData("personal")]
    [InlineData("sensitive")]
    [InlineData("secret")]
    public void Validate_DefaultConfirmationStyle_AcceptsEveryPrivacyClassWithWithheldSpeech(string privacyClassToken)
    {
        // Der Standardstil wird für alle Datenschutzklassen akzeptiert; die Regeln für
        // Spracheingabe und Wiedergabe werden unabhängig davon geprüft.
        Assert.True(PrivacyClassExtensions.TryFromWireToken(privacyClassToken, out var privacyClass));
        var contract = CreateStrictBindingContract(
            variableId: "name",
            fieldId: "nameField",
            valueTypeJson: """{"kind":"string"}""");
        contract.Variables[0].PrivacyClass = privacyClass;
        SetConfirmationStyle(contract.Fields[0], "default");

        var result = FormContractPreflight.Validate(contract);

        Assert.True(result.Ok);
    }

    [Theory]
    [InlineData("none")]
    [InlineData("summarize")]
    public void Validate_NoneAndSummarizeConfirmationStyles_AreNotPrivacyRestricted(string confirmationStyle)
    {
        var contract = CreateStrictBindingContract(
            variableId: "name",
            fieldId: "nameField",
            valueTypeJson: """{"kind":"string"}""");
        contract.Variables[0].PrivacyClass = PrivacyClass.Sensitive;
        SetConfirmationStyle(contract.Fields[0], confirmationStyle);

        var result = FormContractPreflight.Validate(contract);

        Assert.True(result.Ok);
    }
}
