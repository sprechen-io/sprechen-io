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
        var text = LocalizedTextTestData.GermanAndEnglishGreetings();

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
        var text = GermanGreeting();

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
        var text = GermanGreeting();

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

    private static Dictionary<string, string> GermanGreeting()
        => new() { ["de"] = "Hallo" };
}
