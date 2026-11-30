using Sprechen.Forms.Pages;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.Forms.Tests.Pages.IndexModelTestData;
using static Sprechen.Forms.Tests.Pages.IndexModelTestRuntime;

namespace Sprechen.Forms.Tests.Pages;

[Collection(nameof(IndexModelTests))]
public sealed class IndexModelLoadingTests
{
    [Fact]
    public async Task OnGetAsync_WhenCatalogLoadFails_SetsErrorCode()
    {
        var model = new IndexModel(CreateRuntime(_ => throw new InvalidOperationException("Boom")))
        {
            Language = "de"
        };

        await model.OnGetAsync(CancellationToken.None);

        Assert.Equal("CATALOG_LOAD_FAILED", model.ErrorCode);
    }

    [Fact]
    public async Task OnGetAsync_WhenContractLoadFails_SetsErrorCode()
    {
        var catalog = CreateCatalog();

        var model = new IndexModel(CreateRuntime(
            catalog,
            (_, _, _, _) => throw new InvalidOperationException("Contract load failed")))
        {
            Language = "de",
            ApplicationId = "sample.checkout"
        };

        await model.OnGetAsync(CancellationToken.None);

        Assert.Equal("FORM_CONTRACT_LOAD_FAILED", model.ErrorCode);
    }

    [Fact]
    public async Task OnGetAsync_WhenFieldBuildingFails_CausesContractLoadError()
    {
        var catalog = CreateCatalog();
        var contract = CreateContract();

        var model = new IndexModel(CreateRuntime(
            catalog,
            contract,
            (_, _, _) => throw new InvalidOperationException("Field build failed")))
        {
            Language = "de",
            ApplicationId = "sample.checkout"
        };

        await model.OnGetAsync(CancellationToken.None);

        // Feldaufbau und Vertragsladen verwenden dieselbe Fehlerbehandlung.
        Assert.Equal("FORM_CONTRACT_LOAD_FAILED", model.ErrorCode);
    }

    [Fact]
    public async Task OnGetAsync_WithValidContract_PassesLanguageToFieldBuilder()
    {
        var catalog = CreateCatalog();
        var contract = CreateContract();
        string? capturedLanguage = null;

        var model = new IndexModel(CreateRuntime(
            catalog,
            contract,
            (_, lang, _) =>
            {
                capturedLanguage = lang;
                return CreateReferenceForm();
            }))
        {
            Language = "de",
            ApplicationId = "sample.checkout"
        };

        await model.OnGetAsync(CancellationToken.None);

        Assert.Equal("de", capturedLanguage);
    }

    [Fact]
    public async Task OnGetAsync_WhenApplicationUsesInformalPoliteness_PassesPolitenessToBuilderAndContractTextResolution()
    {
        var catalog = CreateCatalog();
        catalog.Applications[0].VoiceDialogSettings = new VoiceDialogSettings
        {
            PolitenessLevel = PolitenessLevel.Informal
        };

        var contract = CreateContract();
        contract.DisplayName = new LocalizedText
        {
            ["de@formal"] = "Ihre Kontaktdaten",
            ["de@informal"] = "Deine Kontaktdaten"
        };
        contract.Description = new LocalizedText
        {
            ["de@formal"] = "Bitte pruefen Sie Ihre Angaben.",
            ["de@informal"] = "Pruefe deine Angaben."
        };

        PolitenessLevel? capturedPoliteness = null;

        var model = new IndexModel(CreateRuntime(
            catalog,
            contract,
            (_, _, politenessLevel) =>
            {
                capturedPoliteness = politenessLevel;
                return CreateReferenceForm();
            }))
        {
            Language = "de",
            ApplicationId = "sample.checkout"
        };

        await model.OnGetAsync(CancellationToken.None);

        Assert.Equal(PolitenessLevel.Informal, capturedPoliteness);
        Assert.Equal("Deine Kontaktdaten", model.FormDisplayName);
        Assert.Equal("Pruefe deine Angaben.", model.FormDescription);
    }
}
