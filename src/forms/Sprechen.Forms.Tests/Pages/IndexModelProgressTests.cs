using static Sprechen.Forms.Tests.Pages.IndexModelTestRuntime;

namespace Sprechen.Forms.Tests.Pages;

[Collection(nameof(IndexModelTests))]
public sealed class IndexModelProgressTests
{
    [Fact]
    public async Task OnGetAsync_WithMultipleFormsInCatalog_SetsProgressInfo()
    {
        var model = CreateGermanMultiFormModel("form1");

        await model.OnGetAsync(CancellationToken.None);

        Assert.Equal(2, model.TotalFormsCount);
        Assert.Equal(1, model.CurrentFormIndex);
    }

    [Fact]
    public async Task OnGetAsync_WithSingleForm_SetsProgressInfoCorrectly()
    {
        var model = CreateGermanCheckoutModel();

        await model.OnGetAsync(CancellationToken.None);

        Assert.Equal(1, model.TotalFormsCount);
        Assert.Equal(1, model.CurrentFormIndex);
    }
}
