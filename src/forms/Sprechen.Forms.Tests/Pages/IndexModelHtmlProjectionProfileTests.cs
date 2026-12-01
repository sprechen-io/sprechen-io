using Sprechen.Forms.Pages;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Xunit;
using static Sprechen.Forms.Tests.Pages.IndexModelTestData;
using static Sprechen.Forms.Tests.Pages.IndexModelTestRuntime;
using static Sprechen.Tests.TestDoubles.CatalogSelectionTestData;

namespace Sprechen.Forms.Tests.Pages;

public sealed class IndexModelHtmlProjectionProfileTests
{
    [Fact]
    public async Task OnGetAsync_ContractWithoutProjections_DefaultsToA11yFirst()
    {
        var model = CreateModel(htmlProjectionProfile: null);

        await model.OnGetAsync(CancellationToken.None);

        Assert.Null(model.ErrorCode);
        Assert.Equal(HtmlProjectionProfiles.A11yFirst, model.HtmlProjectionProfile);
    }

    [Fact]
    public async Task OnGetAsync_ContractWithA11yFirstProfile_ResolvesA11yFirst()
    {
        var model = CreateModel(htmlProjectionProfile: HtmlProjectionProfiles.A11yFirst);

        await model.OnGetAsync(CancellationToken.None);

        Assert.Null(model.ErrorCode);
        Assert.Equal(HtmlProjectionProfiles.A11yFirst, model.HtmlProjectionProfile);
    }

    [Fact]
    public async Task OnGetAsync_ContractWithUnsupportedProfile_SurfacesStableErrorCode()
    {
        var model = CreateModel(htmlProjectionProfile: "highContrast");

        await model.OnGetAsync(CancellationToken.None);

        Assert.Equal(HtmlProjectionProfileResolver.ErrorCodeUnsupportedProfile, model.ErrorCode);
        // Hier wird nur der Fehlercode bereitgestellt; den lokalisierten Text liefert
        // der Textkatalog beim Rendern.
        Assert.Null(model.ErrorMessage);
    }

    private static IndexModel CreateModel(string? htmlProjectionProfile)
    {
        var catalog = CreateCatalog(CreateCheckoutApplication());
        var contract = CreateCheckoutContractWithHtmlProjectionProfile(htmlProjectionProfile);
        return CreateGermanModel(CreateRuntime(catalog, contract), "sample.checkout", "address-demo");
    }
}
