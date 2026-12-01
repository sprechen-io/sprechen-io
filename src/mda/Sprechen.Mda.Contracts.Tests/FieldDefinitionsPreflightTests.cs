using Sprechen.Mda.Contracts.V1.Fields;
using Sprechen.Mda.Contracts.V1.Preflight;
using Sprechen.Mda.Contracts.V1.Identifiers;
using static Sprechen.Mda.Contracts.Tests.ReusableFieldDefinitionTestData;

namespace Sprechen.Mda.Contracts.Tests;

public sealed class FieldDefinitionsPreflightTests
{
    [Fact]
    public void Validate_WhenStrictLocalizationMissingReusableFieldLabel_ReturnsError()
    {
        var catalog = CreateLocalizedCatalog(strictLocalization: true);

        var result = FieldDefinitionsPreflight.Validate(catalog);

        Assert.False(result.Ok);
        Assert.Empty(result.Warnings);
        Assert.Contains(
            result.Errors,
            issue => issue.Code == PreflightCodes.ErrorLocalizationMissing
                && string.Equals(issue.Path, "$.definitions[0].label", StringComparison.Ordinal)
                && string.Equals(issue.Id, "nameFieldDefinition", StringComparison.Ordinal));
    }

    [Fact]
    public void Validate_WhenNonStrictLocalizationMissingReusableFieldLabel_ReturnsWarning()
    {
        var catalog = CreateLocalizedCatalog(strictLocalization: false);

        var result = FieldDefinitionsPreflight.Validate(catalog);

        Assert.True(result.Ok);
        Assert.Empty(result.Errors);
        Assert.Contains(
            result.Warnings,
            issue => issue.Code == PreflightCodes.WarnLocalizationPartial
                && string.Equals(issue.Path, "$.definitions[0].label", StringComparison.Ordinal)
                && string.Equals(issue.Id, "nameFieldDefinition", StringComparison.Ordinal));
    }

    [Fact]
    public void Validate_WhenFieldDefinitionIdIsDuplicate_ReturnsDuplicateAtSecondDefinitionPath()
    {
        var catalog = CreateLocalizedCatalog(strictLocalization: true);
        catalog.SupportedLanguages = ["de"];
        catalog.Definitions.Add(CreateField("nameFieldDefinition", "Name erneut"));

        var result = FieldDefinitionsPreflight.Validate(catalog);

        Assert.False(result.Ok);
        Assert.Contains(
            result.Errors,
            issue => issue.Code == PreflightCodes.ErrorIdDuplicate
                && string.Equals(issue.Path, "$.definitions[1].fieldDefinitionId", StringComparison.Ordinal)
                && string.Equals(issue.Id, "nameFieldDefinition", StringComparison.Ordinal));
    }

    [Fact]
    public void Validate_WhenReusableConstraintTargetsDifferentFieldDefinitionId_ReturnsFeatureNotSupported()
    {
        var definition = CreateField("nameFieldDefinition", "Name");
        definition.FieldConstraints =
        [
            CreateRequiredConstraint(
                "required-name",
                FieldId.From("otherFieldDefinition"),
                "Name ist erforderlich.")
        ];
        var catalog = CreateCatalog(definition, strictLocalization: true, "de");

        var result = FieldDefinitionsPreflight.Validate(catalog);

        Assert.False(result.Ok);
        Assert.Contains(
            result.Errors,
            issue => issue.Code == PreflightCodes.ErrorFeatureNotSupported
                && string.Equals(issue.Path, "$.definitions[0].fieldConstraints[0].target", StringComparison.Ordinal));
    }

    private static FieldDefinitions CreateLocalizedCatalog(bool strictLocalization) =>
        CreateCatalog(CreateField("nameFieldDefinition", "Name"), strictLocalization, "de", "en");
}
