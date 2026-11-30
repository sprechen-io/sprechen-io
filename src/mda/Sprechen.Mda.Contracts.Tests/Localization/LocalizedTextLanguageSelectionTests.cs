using Sprechen.Mda.Contracts.V1.Localization;
using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.Mda.Contracts.Tests.Localization;

[CollectionDefinition(Name)]
public sealed class LocalizedTextResolverCollection
{
    public const string Name = "Localized text resolution";
}

[Collection(LocalizedTextResolverCollection.Name)]
public sealed class LocalizedTextLanguageSelectionTests
{
    [Fact]
    public void Resolve_ReturnsExactMatch_WhenRequestedLanguageIsPresent()
    {
        var text = new Dictionary<string, string>
        {
            ["de"] = "Hallo",
            ["en"] = "Hello"
        };

        var result = LocalizedTextResolver.Resolve(
            text,
            requestedLanguage: "en",
            defaultLanguage: "de",
            supportedLanguages: ["de", "en"],
            strictLocalization: false,
            politenessLevel: PolitenessLevel.Formal);

        Assert.Equal("Hello", result);
    }

    [Fact]
    public void Resolve_FallsBackToBaseLanguage_WhenRequestedLanguageHasRegion()
    {
        var text = new Dictionary<string, string>
        {
            ["de"] = "Hallo"
        };

        var result = LocalizedTextResolver.Resolve(
            text,
            requestedLanguage: "de-CH",
            defaultLanguage: "en",
            supportedLanguages: ["de", "en"],
            strictLocalization: false,
            politenessLevel: PolitenessLevel.Formal);

        Assert.Equal("Hallo", result);
    }

    [Fact]
    public void TryResolve_StrictLocalization_AllowsBaseLanguageFallback()
    {
        var text = new Dictionary<string, string>
        {
            ["de"] = "Hallo"
        };

        var ok = LocalizedTextResolver.TryResolve(
            text,
            requestedLanguage: "de-CH",
            defaultLanguage: "en",
            supportedLanguages: ["de", "en"],
            strictLocalization: true,
            politenessLevel: PolitenessLevel.Formal,
            out var resolved);

        Assert.True(ok);
        Assert.Equal("Hallo", resolved);
    }
}
