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
        var contract = CreateStrictNameContractWithInputModes(["charByChar"]);

        var result = FormContractPreflight.Validate(contract);

        Assert.False(result.Ok);
        Assert.Contains(result.Errors, issue =>
            issue.Code == PreflightCodes.ErrorFeatureNotSupported
            && issue.Path == "$.fields[0].preferredInputModes[0]");
    }

    [Fact]
    public void Validate_WhenPreferredInputModeSpelling_IsAccepted()
    {
        var contract = CreateStrictNameContractWithInputModes(["spelling"]);

        var result = FormContractPreflight.Validate(contract);

        Assert.True(result.Ok);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void Validate_WhenFieldPrefersDigitsOnPlainText_ReturnsTypeIncompatibleError()
    {
        // Zifferneingabe bei einfachem Text ohne passenden Formathinweis
        // gehört nicht zu den zulässigen Kombinationen.
        var contract = CreateStrictNameContractWithInputModes(["digits", "voice"]);

        var result = FormContractPreflight.Validate(contract);

        Assert.False(result.Ok);
        Assert.Contains(result.Errors, issue =>
            issue.Code == PreflightCodes.ErrorFeatureNotSupported
            && issue.Id == "nameField");
    }

    [Fact]
    public void Validate_WhenFieldPrefersDigitsWithDigitFriendlyHint_IsAccepted()
    {
        var contract = CreateStrictNameContractWithInputModes(["digits", "voice"], """{"kind":"string","formatHint":"phone"}""");

        var result = FormContractPreflight.Validate(contract);

        Assert.True(result.Ok);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void Validate_WhenFieldPrefersSpellingOnBoolean_ReturnsTypeIncompatibleError()
    {
        var contract = CreateStrictNameContractWithInputModes(["spelling", "voice"], """{"kind":"boolean"}""");

        var result = FormContractPreflight.Validate(contract);

        Assert.False(result.Ok);
        Assert.Contains(result.Errors, issue =>
            issue.Code == PreflightCodes.ErrorFeatureNotSupported
            && issue.Id == "nameField");
    }

    [Fact]
    public void Validate_WhenFieldPrefersLiteralOnText_IsAccepted()
    {
        var contract = CreateStrictNameContractWithInputModes(["literal", "voice"]);

        var result = FormContractPreflight.Validate(contract);

        Assert.True(result.Ok);
        Assert.Empty(result.Errors);
    }
}
