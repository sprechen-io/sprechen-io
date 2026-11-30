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
        var form = CreateGermanFormDescriptor(FormId.From("form1"), "Form", "Desc");
        form.LatestContractVersion = "2";
        var catalog = CreateCatalogWithForms([form]);

        var result = FormsCatalogPreflight.Validate(catalog);

        Assert.False(result.Ok);
        Assert.Contains(result.Errors, e => e.Code == PreflightCodes.ErrorVersionInvariantBroken);
    }

    [Fact]
    public void Validate_WhenPrerequisiteFormMissing_ReturnsError()
    {
        var form = CreateGermanFormDescriptor(FormId.From("form1"), "Form", "Desc");
        form.PrerequisiteForms = ["nonexistent"];
        var catalog = CreateCatalogWithForms([form]);

        var result = FormsCatalogPreflight.Validate(catalog);

        Assert.False(result.Ok);
        Assert.Contains(result.Errors, e => e.Code == PreflightCodes.ErrorRefMissing && e.Id == "nonexistent");
    }

    [Fact]
    public void Validate_WhenPrerequisiteCycleExists_ReturnsError()
    {
        var firstForm = CreateGermanFormDescriptor(FormId.From("formA"), "Form A", "Desc");
        firstForm.PrerequisiteForms = ["formB"];
        var secondForm = CreateGermanFormDescriptor(FormId.From("formB"), "Form B", "Desc");
        secondForm.PrerequisiteForms = ["formA"];
        var catalog = CreateCatalogWithForms([firstForm, secondForm]);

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
