using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Preflight;
using static Sprechen.Mda.Contracts.Tests.FormContractPreflightTestData;

namespace Sprechen.Mda.Contracts.Tests.Preflight.Validators;

[Collection(FormPreflightValidatorCollection.Name)]
public sealed class FormPreflightLocalizationValidatorTests
{
    [Fact]
    public void FormLocalizationCoverageValidator_AllowsCoveredLocalization()
    {
        var (errors, warnings) = Validate(CreateStrictNameContract());

        Assert.Empty(errors);
        Assert.Empty(warnings);
    }

    [Fact]
    public void FormLocalizationCoverageValidator_ReturnsMissingLocalizationAsErrorWhenStrict()
    {
        var contract = CreateStrictNameContract();
        contract.Fields[0].Label.Clear();
        var (errors, warnings) = Validate(contract);

        Assert.Contains(errors, issue => issue.Code == PreflightCodes.ErrorLocalizationMissing && issue.Id == "nameField");
        Assert.Empty(warnings);
    }

    [Fact]
    public void FormLocalizationCoverageValidator_ReturnsMissingLocalizationAsWarningWhenNotStrict()
    {
        var contract = CreateStrictNameContract();
        contract.StrictLocalization = false;
        contract.Fields[0].Label.Clear();
        var (errors, warnings) = Validate(contract);

        Assert.Empty(errors);
        Assert.Contains(warnings, issue => issue.Code == PreflightCodes.WarnLocalizationPartial && issue.Id == "nameField");
    }

    private static (List<PreflightIssue> Errors, List<PreflightIssue> Warnings) Validate(FormContract contract)
    {
        var errors = new List<PreflightIssue>();
        var warnings = new List<PreflightIssue>();
        new FormLocalizationCoverageValidator().Validate(contract, errors, warnings);
        return (errors, warnings);
    }
}
