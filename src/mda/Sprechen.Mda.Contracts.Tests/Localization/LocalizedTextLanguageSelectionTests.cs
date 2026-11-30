using Sprechen.Mda.Contracts.V1.Localization;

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
        var fixture = LocalizedTextTestData.GermanAndEnglishGreetings(requestedLanguage: "en");

        var result = fixture.Resolve();

        Assert.Equal("Hello", result);
    }

    [Fact]
    public void Resolve_FallsBackToBaseLanguage_WhenRequestedLanguageHasRegion()
    {
        var fixture = LocalizedTextTestData.SwissGermanRequest(strictLocalization: false);

        var result = fixture.Resolve();

        Assert.Equal("Hallo", result);
    }

    [Fact]
    public void TryResolve_StrictLocalization_AllowsBaseLanguageFallback()
    {
        var fixture = LocalizedTextTestData.SwissGermanRequest(strictLocalization: true);

        var ok = fixture.TryResolve(LocalizedTextResolver.TryResolve, out var resolved);

        Assert.True(ok);
        Assert.Equal("Hallo", resolved);
    }
}
