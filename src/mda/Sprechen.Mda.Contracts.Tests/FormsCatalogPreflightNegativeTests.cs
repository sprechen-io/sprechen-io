using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.Identifiers;
using Sprechen.Mda.Contracts.V1.Preflight;
using Xunit;
using static Sprechen.Mda.Contracts.Tests.FormsCatalogPreflightAssertions;
using static Sprechen.Mda.Contracts.Tests.FormsCatalogPreflightTestData;

namespace Sprechen.Mda.Contracts.Tests;

public sealed class FormsCatalogPreflightNegativeTests
{
    [Fact]
    public void Validate_WhenDuplicateApplicationId_ReturnsError()
    {
        var catalog = CreateValidCatalog();
        catalog.Applications.Add(CreateDuplicateApplication("app1", "form1"));

        var result = FormsCatalogPreflight.Validate(catalog);

        Assert.False(result.Ok);
        Assert.Contains(result.Errors, e => e.Code == PreflightCodes.ErrorIdDuplicate && e.Id == "app1");
    }

    [Fact]
    public void Validate_WhenDuplicateApplicationIdDiffersOnlyByCase_ReturnsError()
    {
        var catalog = CreateValidCatalog();
        catalog.Applications.Add(CreateDuplicateApplication("APP1", "form2"));

        var result = FormsCatalogPreflight.Validate(catalog);

        Assert.False(result.Ok);
        Assert.Contains(result.Errors, e => e.Code == PreflightCodes.ErrorIdDuplicate && e.Id == "APP1");
    }

    [Fact]
    public void Validate_WhenDefaultLanguageNotInSupported_ReturnsError()
    {
        var catalog = CreateBilingualCatalog();
        catalog.Applications[0].DefaultLanguage = "fr";

        var result = FormsCatalogPreflight.Validate(catalog);

        Assert.False(result.Ok);
        Assert.Contains(result.Errors, e => e.Code == PreflightCodes.ErrorLanguageInvariantBroken);
    }

    [Fact]
    public void Validate_WhenLocalizationMissing_ReturnsError()
    {
        var catalog = CreateBilingualCatalog();
        var application = catalog.Applications[0];
        application.DisplayName.Remove("en");
        application.Description.Remove("en");
        var form = application.Forms[0];
        form.DisplayName.Remove("en");
        form.Description.Remove("en");

        var result = FormsCatalogPreflight.Validate(catalog);

        Assert.False(result.Ok);
        Assert.Contains(result.Errors, e => e.Code == PreflightCodes.ErrorLocalizationMissing);
        AssertNoSelectionNameErrors(result);
    }

    [Fact]
    public void Validate_WhenTagsContainNonAscii_ReturnsWarning()
    {
        var catalog = CreateValidCatalog();
        catalog.Applications[0].Tags = ["büro", "formulär"];

        var result = FormsCatalogPreflight.Validate(catalog);

        Assert.True(result.Ok);
        Assert.Equal(2, result.Warnings.Count);
        Assert.All(result.Warnings, w => Assert.Equal(PreflightCodes.WarnTagNonAscii, w.Code));

        Assert.All(result.Warnings, w => Assert.Equal("app1", w.Id));
        Assert.Contains(result.Warnings, w => w.Path == "$.applications[0].tags[0]");
        Assert.Contains(result.Warnings, w => w.Path == "$.applications[0].tags[1]");
    }

    [Fact]
    public void Validate_WhenValidCatalog_ReturnsOk()
    {
        var catalog = CreateValidCatalog();

        var result = FormsCatalogPreflight.Validate(catalog);

        Assert.True(result.Ok);
        Assert.Empty(result.Errors);
        Assert.Empty(result.Warnings);
    }

    private static FormsCatalog CreateBilingualCatalog()
    {
        var form = CreateGermanFormDescriptor(FormId.From("form1"), "Form", "Desc");
        form.DisplayName["en"] = "Form";
        form.Description["en"] = "Desc";

        return CreateCatalogWithApplication(new ApplicationDescriptor
        {
            ApplicationId = "app1",
            DisplayName = new LocalizedText { ["de"] = "App", ["en"] = "App" },
            Description = new LocalizedText { ["de"] = "Desc", ["en"] = "Desc" },
            SupportedLanguages = ["de", "en"],
            DefaultLanguage = "de",
            Forms = [form]
        });
    }

    private static ApplicationDescriptor CreateDuplicateApplication(string applicationId, string formId) => new()
    {
        ApplicationId = applicationId,
        DisplayName = new LocalizedText { ["de"] = "Dupe" },
        Description = new LocalizedText { ["de"] = "Dupe" },
        SupportedLanguages = ["de"],
        DefaultLanguage = "de",
        Forms =
        [
            CreateGermanFormDescriptor(FormId.From(formId), "Form", "Desc")
        ]
    };
}
