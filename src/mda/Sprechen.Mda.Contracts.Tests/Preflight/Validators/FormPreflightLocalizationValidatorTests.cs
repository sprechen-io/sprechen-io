using Sprechen.Mda.Contracts.V1.Preflight;
using static Sprechen.Mda.Contracts.Tests.FormContractPreflightTestData;

namespace Sprechen.Mda.Contracts.Tests.Preflight.Validators;

[Collection(FormPreflightValidatorCollection.Name)]
public sealed class FormPreflightLocalizationValidatorTests
{
    [Fact]
    public void FormLocalizationCoverageValidator_AllowsCoveredLocalization()
    {
        var errors = new List<PreflightIssue>();
        var warnings = new List<PreflightIssue>();

        new FormLocalizationCoverageValidator().Validate(CreateStrictNameContract(), errors, warnings);

        Assert.Empty(errors);
        Assert.Empty(warnings);
    }

    [Fact]
    public void FormLocalizationCoverageValidator_ReturnsMissingLocalizationAsErrorWhenStrict()
    {
        var contract = CreateStrictNameContract();
        contract.Fields[0].Label.Clear();
        var errors = new List<PreflightIssue>();
        var warnings = new List<PreflightIssue>();

        new FormLocalizationCoverageValidator().Validate(contract, errors, warnings);

        Assert.Contains(errors, issue => issue.Code == PreflightCodes.ErrorLocalizationMissing && issue.Id == "nameField");
        Assert.Empty(warnings);
    }

    [Fact]
    public void FormLocalizationCoverageValidator_ReturnsMissingLocalizationAsWarningWhenNotStrict()
    {
        var contract = CreateStrictNameContract();
        contract.StrictLocalization = false;
        contract.Fields[0].Label.Clear();
        var errors = new List<PreflightIssue>();
        var warnings = new List<PreflightIssue>();

        new FormLocalizationCoverageValidator().Validate(contract, errors, warnings);

        Assert.Empty(errors);
        Assert.Contains(warnings, issue => issue.Code == PreflightCodes.WarnLocalizationPartial && issue.Id == "nameField");
    }
}
