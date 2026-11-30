using Sprechen.Mda.Contracts.V1.Localization;
using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.Mda.Contracts.Tests.Localization;

[Collection(LocalizedTextResolverCollection.Name)]
public sealed class LocalizedTextFallbackTests
{
    [Fact]
    public void Resolve_FallsBackToDefaultLanguage_WhenRequestedLanguageIsMissing()
    {
        var text = new Dictionary<string, string>
        {
            ["de"] = "Hallo",
            ["en"] = "Hello"
        };

        var result = LocalizedTextResolver.Resolve(
            text,
            requestedLanguage: "fr",
            defaultLanguage: "de",
            supportedLanguages: ["de", "en"],
            strictLocalization: false,
            politenessLevel: PolitenessLevel.Formal);

        Assert.Equal("Hallo", result);
    }

    [Fact]
    public void Resolve_FallsBackToFirstSupportedLanguage_WhenRequestedAndDefaultAreMissing()
    {
        var text = new Dictionary<string, string>
        {
            ["en"] = "Hello"
        };

        var result = LocalizedTextResolver.Resolve(
            text,
            requestedLanguage: "fr",
            defaultLanguage: "de",
            supportedLanguages: ["en", "de"],
            strictLocalization: false,
            politenessLevel: PolitenessLevel.Formal);

        Assert.Equal("Hello", result);
    }

    [Fact]
    public void TryResolve_ReturnsFalse_WhenNoDeterministicFallbackExists()
    {
        var text = new Dictionary<string, string>
        {
            ["it"] = "Ciao"
        };

        var ok = LocalizedTextResolver.TryResolve(
            text,
            requestedLanguage: "fr",
            defaultLanguage: "de",
            supportedLanguages: ["en"],
            strictLocalization: false,
            politenessLevel: PolitenessLevel.Formal,
            out var resolved);

        Assert.False(ok);
        Assert.Equal(string.Empty, resolved);
    }

    [Fact]
    public void TryResolve_StrictLocalization_DoesNotFallBackToDefaultOrSupportedLanguages()
    {
        var text = new Dictionary<string, string>
        {
            ["en"] = "Hello"
        };

        var ok = LocalizedTextResolver.TryResolve(
            text,
            requestedLanguage: "fr",
            defaultLanguage: "en",
            supportedLanguages: ["en"],
            strictLocalization: true,
            politenessLevel: PolitenessLevel.Formal,
            out var resolved);

        Assert.False(ok);
        Assert.Equal(string.Empty, resolved);
    }

    [Fact]
    public void TryResolve_StrictLocalization_WithPoliteness_DoesNotFallBackToDefaultLanguage()
    {
        var text = new Dictionary<string, string>
        {
            ["en@formal"] = "Hello"
        };

        var ok = LocalizedTextResolver.TryResolve(
            text,
            requestedLanguage: "fr",
            defaultLanguage: "en",
            supportedLanguages: ["en"],
            strictLocalization: true,
            politenessLevel: PolitenessLevel.Formal,
            out var resolved);

        Assert.False(ok);
        Assert.Equal(string.Empty, resolved);
    }

    [Fact]
    public void PolicyTryResolve_StrictLocalization_DoesNotFallBackToDefaultLanguage()
    {
        var text = new Dictionary<string, string>
        {
            ["en@formal"] = "Hello"
        };
        var policy = new LocalizedTextResolutionPolicy();

        var ok = policy.TryResolve(
            text,
            requestedLanguage: "fr",
            defaultLanguage: "en",
            supportedLanguages: ["en"],
            strictLocalization: true,
            politenessLevel: PolitenessLevel.Formal,
            out var resolved);

        Assert.False(ok);
        Assert.Equal(string.Empty, resolved);
    }
}
