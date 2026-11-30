using System.Text.Json;
using Sprechen.Mda.Contracts.V1.Preflight;
using static Sprechen.Mda.Contracts.Tests.FormContractPreflightTestData;

namespace Sprechen.Mda.Contracts.Tests;

[CollectionDefinition(Name)]
public sealed class FormContractPreflightInputModeCollection
{
    public const string Name = "Form contract input mode preflight";
}

[Collection(FormContractPreflightInputModeCollection.Name)]
public sealed class FormContractPreflightInputModeTests
{
    [Fact]
    public void Validate_WhenPreferredInputModeUnsupported_ReturnsFeatureNotSupportedError()
    {
        var contract = CreateStrictNameContract();
        contract.Fields[0].PreferredInputModes = ["charByChar"];

        var result = FormContractPreflight.Validate(contract);

        Assert.False(result.Ok);
        Assert.Contains(result.Errors, issue =>
            issue.Code == PreflightCodes.ErrorFeatureNotSupported
            && issue.Path == "$.fields[0].preferredInputModes[0]");
    }

    [Fact]
    public void Validate_WhenPreferredInputModeSpelling_IsAccepted()
    {
        var contract = CreateStrictNameContract();
        contract.Fields[0].PreferredInputModes = ["spelling"];

        var result = FormContractPreflight.Validate(contract);

        Assert.True(result.Ok);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void Validate_WhenFieldPrefersDigitsOnPlainText_ReturnsTypeIncompatibleError()
    {
        // Zifferneingabe bei einfachem Text ohne passenden Formathinweis
        // gehört nicht zu den zulässigen Kombinationen.
        var contract = CreateStrictNameContract();
        contract.Fields[0].PreferredInputModes = ["digits", "voice"];

        var result = FormContractPreflight.Validate(contract);

        Assert.False(result.Ok);
        Assert.Contains(result.Errors, issue =>
            issue.Code == PreflightCodes.ErrorFeatureNotSupported
            && issue.Id == "nameField");
    }

    [Fact]
    public void Validate_WhenFieldPrefersDigitsWithDigitFriendlyHint_IsAccepted()
    {
        var contract = CreateStrictNameContract();
        contract.Variables[0].ValueType = JsonDocument.Parse("""{"kind":"string","formatHint":"phone"}""").RootElement;
        contract.Fields[0].PreferredInputModes = ["digits", "voice"];

        var result = FormContractPreflight.Validate(contract);

        Assert.True(result.Ok);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void Validate_WhenFieldPrefersSpellingOnBoolean_ReturnsTypeIncompatibleError()
    {
        var contract = CreateStrictNameContract();
        contract.Variables[0].ValueType = JsonDocument.Parse("""{"kind":"boolean"}""").RootElement;
        contract.Fields[0].PreferredInputModes = ["spelling", "voice"];

        var result = FormContractPreflight.Validate(contract);

        Assert.False(result.Ok);
        Assert.Contains(result.Errors, issue =>
            issue.Code == PreflightCodes.ErrorFeatureNotSupported
            && issue.Id == "nameField");
    }

    [Fact]
    public void Validate_WhenFieldPrefersLiteralOnText_IsAccepted()
    {
        var contract = CreateStrictNameContract();
        contract.Fields[0].PreferredInputModes = ["literal", "voice"];

        var result = FormContractPreflight.Validate(contract);

        Assert.True(result.Ok);
        Assert.Empty(result.Errors);
    }
}
