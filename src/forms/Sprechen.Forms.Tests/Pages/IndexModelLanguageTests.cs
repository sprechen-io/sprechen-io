using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Sprechen.Forms.Pages;
using static Sprechen.Forms.Tests.Pages.IndexModelTestData;
using static Sprechen.Forms.Tests.Pages.IndexModelTestRuntime;

namespace Sprechen.Forms.Tests.Pages;

[Collection(nameof(IndexModelTests))]
public sealed class IndexModelLanguageTests
{
    [Fact]
    public async Task OnGetAsync_WithApplicationNotSupportingLanguage_FiltersByLanguage()
    {
        var catalog = CreateCatalog();

        var model = new IndexModel(CreateRuntime(catalog))
        {
            Language = "en"
        };

        await model.OnGetAsync(CancellationToken.None);

        Assert.Single(model.Applications);
        Assert.Equal("sample.english-only", model.Applications[0].Id);
    }

    [Fact]
    public async Task OnGetAsync_WithNullLanguage_UsesBrowserLanguageWhenSupported()
    {
        var catalog = CreateCatalog();

        var model = new IndexModel(CreateRuntime(catalog))
        {
            Language = null
        };

        SetAcceptLanguage(model, "en-US,en;q=0.9");

        await model.OnGetAsync(CancellationToken.None);

        Assert.Equal("en", model.SelectedLanguage);
    }

    [Fact]
    public async Task OnGetAsync_WithNullLanguageAndUnsupportedBrowserLanguage_DefaultsToDe()
    {
        var catalog = CreateCatalog();

        var model = new IndexModel(CreateRuntime(catalog))
        {
            Language = null
        };

        SetAcceptLanguage(model, "pl-PL,pl;q=0.9");

        await model.OnGetAsync(CancellationToken.None);

        Assert.Equal("de", model.SelectedLanguage);
    }

    private static void SetAcceptLanguage(IndexModel model, string acceptLanguage)
    {
        var context = new DefaultHttpContext();
        context.Request.Headers["Accept-Language"] = acceptLanguage;
        model.PageContext = new PageContext { HttpContext = context };
    }
}
