using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.Identifiers;
using Sprechen.Mda.Contracts.V1.Preflight;
using Xunit;
using static Sprechen.Mda.Contracts.Tests.FormsCatalogPreflightTestData;

namespace Sprechen.Mda.Contracts.Tests;

public sealed class FormsCatalogFormPreflightTests
{
    [Fact]
    public void Validate_WhenLatestNotInAvailable_ReturnsError()
    {
        var catalog = CreateCatalogWithForms(
        [
            new FormDescriptor
            {
                FormId = FormId.From("form1"),
                DisplayName = new LocalizedText { ["de"] = "Form" },
                Description = new LocalizedText { ["de"] = "Desc" },
                LatestContractVersion = "2",
                AvailableContractVersions = ["1"]
            }
        ]);

        var result = FormsCatalogPreflight.Validate(catalog);

        Assert.False(result.Ok);
        Assert.Contains(result.Errors, e => e.Code == PreflightCodes.ErrorVersionInvariantBroken);
    }

    [Fact]
    public void Validate_WhenPrerequisiteFormMissing_ReturnsError()
    {
        var catalog = CreateCatalogWithForms(
        [
            new FormDescriptor
            {
                FormId = FormId.From("form1"),
                DisplayName = new LocalizedText { ["de"] = "Form" },
                Description = new LocalizedText { ["de"] = "Desc" },
                LatestContractVersion = "1",
                AvailableContractVersions = ["1"],
                PrerequisiteForms = ["nonexistent"]
            }
        ]);

        var result = FormsCatalogPreflight.Validate(catalog);

        Assert.False(result.Ok);
        Assert.Contains(result.Errors, e => e.Code == PreflightCodes.ErrorRefMissing && e.Id == "nonexistent");
    }

    [Fact]
    public void Validate_WhenPrerequisiteCycleExists_ReturnsError()
    {
        var catalog = CreateCatalogWithForms(
        [
            new FormDescriptor
            {
                FormId = FormId.From("formA"),
                DisplayName = new LocalizedText { ["de"] = "Form A" },
                Description = new LocalizedText { ["de"] = "Desc" },
                LatestContractVersion = "1",
                AvailableContractVersions = ["1"],
                PrerequisiteForms = ["formB"]
            },
            new FormDescriptor
            {
                FormId = FormId.From("formB"),
                DisplayName = new LocalizedText { ["de"] = "Form B" },
                Description = new LocalizedText { ["de"] = "Desc" },
                LatestContractVersion = "1",
                AvailableContractVersions = ["1"],
                PrerequisiteForms = ["formA"]
            }
        ]);

        var result = FormsCatalogPreflight.Validate(catalog);

        Assert.False(result.Ok);
        Assert.Contains(result.Errors, e =>
            e.Code == PreflightCodes.ErrorPrerequisiteCycle &&
            e.Path == "$.applications[0].forms" &&
            e.Id == "formA");
    }

    private static FormsCatalog CreateCatalogWithForms(List<FormDescriptor> forms) =>
        CreateCatalogWithApplication(new ApplicationDescriptor
        {
            ApplicationId = "app1",
            DisplayName = new LocalizedText { ["de"] = "App" },
            Description = new LocalizedText { ["de"] = "Desc" },
            SupportedLanguages = ["de"],
            DefaultLanguage = "de",
            Forms = forms
        });
}
