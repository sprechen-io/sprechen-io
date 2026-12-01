using System.Text.Json;
using Sprechen.Forms.Pages;
using Sprechen.Forms.Pages.Models;
using static Sprechen.Tests.TestDoubles.CatalogSelectionTestData;

namespace Sprechen.Forms.Tests.Pages;

public sealed class FormsNavigationManifestJsonBuilderTests
{
    [Fact]
    public void Build_PreservesCamelCaseJsonAndTrimsNavigationMetadata()
    {
        var builder = new FormsNavigationManifestJsonBuilder(new FormsNavigationManifestProjector());

        var application = CreateCheckoutApplication();
        var addressForm = application.Forms.Single();
        addressForm.PrerequisiteForms = [" prerequisite-form ", ""];
        addressForm.SharedVariables = [" customerId ", " "];

        var json = builder.Build(
            application,
            [new FormOption("address-demo", "Adresse", "1", 1)]);

        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        var form = root.GetProperty("forms")[0];

        Assert.Equal("sample.checkout", root.GetProperty("applicationId").GetString());
        Assert.Equal("address-demo", form.GetProperty("formId").GetString());
        Assert.Equal("prerequisite-form", form.GetProperty("prerequisiteForms")[0].GetString());
        Assert.Equal("customerId", form.GetProperty("sharedVariables")[0].GetString());
    }
}
