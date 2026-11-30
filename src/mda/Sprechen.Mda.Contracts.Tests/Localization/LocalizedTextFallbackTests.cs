using Sprechen.Mda.Contracts.V1.Localization;
using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.Mda.Contracts.Tests.Localization;

[Collection(LocalizedTextResolverCollection.Name)]
public sealed class LocalizedTextFallbackTests
{
    [Fact]
    public void Resolve_FallsBackToDefaultLanguage_WhenRequestedLanguageIsMissing()
    {
        var fixture = LocalizedTextTestData.GermanAndEnglishGreetings(requestedLanguage: "fr");

        var result = fixture.Resolve();

        Assert.Equal("Hallo", result);
    }

    [Fact]
    public void Resolve_FallsBackToFirstSupportedLanguage_WhenRequestedAndDefaultAreMissing()
    {
        var text = EnglishGreeting();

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
        var fixture = LocalizedTextTestData.StrictFrenchRequest(EnglishGreeting());

        var ok = fixture.TryResolve(LocalizedTextResolver.TryResolve, out var resolved);

        Assert.False(ok);
        Assert.Equal(string.Empty, resolved);
    }

    [Fact]
    public void TryResolve_StrictLocalization_WithPoliteness_DoesNotFallBackToDefaultLanguage()
    {
        var fixture = LocalizedTextTestData.StrictFrenchRequest(FormalEnglishGreeting());

        var ok = fixture.TryResolve(LocalizedTextResolver.TryResolve, out var resolved);

        Assert.False(ok);
        Assert.Equal(string.Empty, resolved);
    }

    [Fact]
    public void PolicyTryResolve_StrictLocalization_DoesNotFallBackToDefaultLanguage()
    {
        var fixture = LocalizedTextTestData.StrictFrenchRequest(FormalEnglishGreeting());
        var policy = new LocalizedTextResolutionPolicy();

        var ok = fixture.TryResolve(policy.TryResolve, out var resolved);

        Assert.False(ok);
        Assert.Equal(string.Empty, resolved);
    }

    private static Dictionary<string, string> EnglishGreeting()
        => new() { ["en"] = "Hello" };

    private static Dictionary<string, string> FormalEnglishGreeting()
        => new() { ["en@formal"] = "Hello" };
}
