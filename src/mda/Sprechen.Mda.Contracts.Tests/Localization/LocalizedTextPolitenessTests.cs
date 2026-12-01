using Sprechen.Mda.Contracts.V1.Localization;
using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.Mda.Contracts.Tests.Localization;

[Collection(LocalizedTextResolverCollection.Name)]
public sealed class LocalizedTextPolitenessTests
{
    [Fact]
    public void Resolve_WithPoliteness_UsesLanguageVariantBeforeBaseLanguageEntry()
    {
        var fixture = CreateGermanGreetingResolution();

        var result = fixture.Resolve();

        Assert.Equal("Hi", result);
    }

    [Fact]
    public void PolicyResolve_UsesLanguageVariantBeforeBaseLanguageEntry()
    {
        var fixture = CreateGermanGreetingResolution();
        var policy = new LocalizedTextResolutionPolicy();

        var result = fixture.Resolve(policy.Resolve);

        Assert.Equal("Hi", result);
    }

    [Fact]
    public void Resolve_WithPoliteness_UsesBaseLanguageVariantForRegionRequest()
    {
        var text = new Dictionary<string, string>
        {
            ["de@formal"] = "Guten Tag"
        };

        var result = CreateBilingualGreetingResolution(text, "de-CH", PolitenessLevel.Formal).Resolve();

        Assert.Equal("Guten Tag", result);
    }

    [Fact]
    public void Resolve_WithPoliteness_FallsBackToNeutralLanguageEntryWhenVariantMissing()
    {
        var text = new Dictionary<string, string>
        {
            ["de"] = "Guten Tag"
        };

        var result = CreateBilingualGreetingResolution(text, "de", PolitenessLevel.Informal).Resolve();

        Assert.Equal("Guten Tag", result);
    }

    private static LocalizedTextTestData CreateGermanGreetingResolution() => new(
        GermanGreetingWithInformalVariant(),
        requestedLanguage: "de",
        defaultLanguage: "de",
        supportedLanguages: ["de"],
        strictLocalization: false,
        politenessLevel: PolitenessLevel.Informal);

    private static LocalizedTextTestData CreateBilingualGreetingResolution(
        Dictionary<string, string> text,
        string requestedLanguage,
        PolitenessLevel politenessLevel) => new(
        text,
        requestedLanguage,
        defaultLanguage: "en",
        supportedLanguages: ["de", "en"],
        strictLocalization: false,
        politenessLevel: politenessLevel);

    private static Dictionary<string, string> GermanGreetingWithInformalVariant()
        => new() { ["de"] = "Guten Tag", ["de@informal"] = "Hi" };
}
