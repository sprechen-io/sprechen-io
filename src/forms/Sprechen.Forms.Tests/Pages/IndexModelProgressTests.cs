using Sprechen.Forms.Pages;
using static Sprechen.Forms.Tests.Pages.IndexModelTestData;
using static Sprechen.Forms.Tests.Pages.IndexModelTestRuntime;

namespace Sprechen.Forms.Tests.Pages;

[Collection(nameof(IndexModelTests))]
public sealed class IndexModelProgressTests
{
    [Fact]
    public async Task OnGetAsync_WithMultipleFormsInCatalog_SetsProgressInfo()
    {
        var catalog = CreateCatalogWithMultipleForms();
        var contract = CreateContract("sample.multi", "form1");

        var model = new IndexModel(CreateRuntime(catalog, contract))
        {
            Language = "de",
            ApplicationId = "sample.multi",
            FormId = "form1"
        };

        await model.OnGetAsync(CancellationToken.None);

        Assert.Equal(2, model.TotalFormsCount);
        Assert.Equal(1, model.CurrentFormIndex);
    }

    [Fact]
    public async Task OnGetAsync_WithSingleForm_SetsProgressInfoCorrectly()
    {
        var catalog = CreateCatalog();
        var contract = CreateContract();

        var model = new IndexModel(CreateRuntime(catalog, contract))
        {
            Language = "de",
            ApplicationId = "sample.checkout"
        };

        await model.OnGetAsync(CancellationToken.None);

        Assert.Equal(1, model.TotalFormsCount);
        Assert.Equal(1, model.CurrentFormIndex);
    }
}
