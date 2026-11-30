using Sprechen.Forms.Pages;
using static Sprechen.Forms.Tests.Pages.IndexModelTestData;
using static Sprechen.Forms.Tests.Pages.IndexModelTestRuntime;

namespace Sprechen.Forms.Tests.Pages;

[Collection(nameof(IndexModelTests))]
public sealed class IndexModelTests
{
    [Fact]
    public async Task OnGetAsync_WhenSingleFormAppSelected_AutoSelectsFormAndBuildsFields()
    {
        var catalog = CreateCatalog();
        var contract = CreateContract();
        var expectedFields = CreateEmailFields();

        var model = new IndexModel(CreateRuntime(
            catalog,
            contract,
            (_, _, _) => CreateReferenceForm(expectedFields)))
        {
            Language = "de",
            ApplicationId = "sample.checkout"
        };

        await model.OnGetAsync(CancellationToken.None);

        Assert.Equal("de", model.SelectedLanguage);
        Assert.Equal("sample.checkout", model.SelectedApplicationId);
        Assert.Equal("address-demo", model.SelectedFormId);
        Assert.Single(model.Fields);
        Assert.Equal(expectedFields[0], model.Fields[0]);
        Assert.NotNull(model.Surface);
        Assert.Single(model.Surface!.FieldGroups);

        Assert.Single(model.Applications);
        Assert.Single(model.Forms);
    }

    [Fact]
    public async Task OnGetAsync_WithNoApplicationId_OnlySetsLanguageAndApplications()
    {
        var catalog = CreateCatalog();

        var model = new IndexModel(CreateRuntime(catalog))
        {
            Language = "de"
        };

        await model.OnGetAsync(CancellationToken.None);

        Assert.Equal("de", model.SelectedLanguage);
        Assert.Equal(string.Empty, model.SelectedApplicationId);
        Assert.Single(model.Applications);
    }

    [Fact]
    public async Task OnGetAsync_WithInvalidApplicationId_ClearsSelection()
    {
        var catalog = CreateCatalog();

        var model = new IndexModel(CreateRuntime(catalog))
        {
            Language = "de",
            ApplicationId = "nonexistent.app"
        };

        await model.OnGetAsync(CancellationToken.None);

        Assert.Equal(string.Empty, model.SelectedApplicationId);
    }

    [Fact]
    public async Task OnGetAsync_WithMultipleForms_ShowsAllForms()
    {
        var catalog = CreateCatalogWithMultipleForms();

        var model = new IndexModel(CreateRuntime(catalog))
        {
            Language = "de",
            ApplicationId = "sample.multi"
        };

        await model.OnGetAsync(CancellationToken.None);

        Assert.Equal(2, model.Forms.Count);

        Assert.Equal(string.Empty, model.SelectedFormId);
    }

    [Fact]
    public async Task OnGetAsync_WithExplicitFormId_SelectsSpecifiedForm()
    {
        var catalog = CreateCatalogWithMultipleForms();
        var contract = CreateContract("sample.multi", "form2");

        var model = new IndexModel(CreateRuntime(catalog, contract))
        {
            Language = "de",
            ApplicationId = "sample.multi",
            FormId = "form2"
        };

        await model.OnGetAsync(CancellationToken.None);

        Assert.Equal("form2", model.SelectedFormId);
    }

    [Fact]
    public async Task OnGetAsync_WhenApplicationChangedFromPrevious_ResetsFormSelection()
    {
        var catalog = CreateCatalog(
            CreateMultiFormApplication("Mehrfach-Formular"),
            CreateGermanApplication(
                "sample.checkout",
                "Checkout",
                CreateGermanForm("checkout-form-1", "Checkout Formular 1"),
                CreateGermanForm("checkout-form-2", "Checkout Formular 2")));

        var model = new IndexModel(CreateRuntime(catalog))
        {
            Language = "de",
            PreviousApplicationId = "sample.multi",
            ApplicationId = "sample.checkout",
            FormId = "form1"
        };

        await model.OnGetAsync(CancellationToken.None);

        Assert.Equal(string.Empty, model.SelectedFormId);
        Assert.Equal("sample.checkout", model.SelectedApplicationId);
        Assert.Equal(2, model.Forms.Count);
    }

    [Fact]
    public async Task OnGetAsync_WhenApplicationUnchanged_UsesFormFromQuery()
    {
        var catalog = CreateCatalogWithMultipleForms();
        var contract = CreateContract("sample.multi", "form2");

        var model = new IndexModel(CreateRuntime(catalog, contract))
        {
            Language = "de",
            PreviousApplicationId = "sample.multi",
            ApplicationId = "sample.multi",
            FormId = "form2"
        };

        await model.OnGetAsync(CancellationToken.None);

        Assert.Equal("form2", model.SelectedFormId);
    }

    [Fact]
    public async Task OnGetAsync_WithInvalidFormId_ClearsSelection()
    {
        var catalog = CreateCatalog();

        var model = new IndexModel(CreateRuntime(catalog))
        {
            Language = "de",
            ApplicationId = "sample.checkout",
            FormId = "nonexistent-form"
        };

        await model.OnGetAsync(CancellationToken.None);

        Assert.NotEqual("nonexistent-form", model.SelectedFormId);
    }
}
