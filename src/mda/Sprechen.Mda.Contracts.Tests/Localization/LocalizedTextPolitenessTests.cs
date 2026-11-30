using Sprechen.Mda.Contracts.V1.Localization;
using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.Mda.Contracts.Tests.Localization;

[Collection(LocalizedTextResolverCollection.Name)]
public sealed class LocalizedTextPolitenessTests
{
    [Fact]
    public void Resolve_WithPoliteness_UsesLanguageVariantBeforeBaseLanguageEntry()
    {
        var text = new Dictionary<string, string>
        {
            ["de"] = "Guten Tag",
            ["de@informal"] = "Hi"
        };

        var result = LocalizedTextResolver.Resolve(
            text,
            requestedLanguage: "de",
            defaultLanguage: "de",
            supportedLanguages: ["de"],
            strictLocalization: false,
            politenessLevel: PolitenessLevel.Informal);

        Assert.Equal("Hi", result);
    }

    [Fact]
    public void PolicyResolve_UsesLanguageVariantBeforeBaseLanguageEntry()
    {
        var text = new Dictionary<string, string>
        {
            ["de"] = "Guten Tag",
            ["de@informal"] = "Hi"
        };
        var policy = new LocalizedTextResolutionPolicy();

        var result = policy.Resolve(
            text,
            requestedLanguage: "de",
            defaultLanguage: "de",
            supportedLanguages: ["de"],
            strictLocalization: false,
            politenessLevel: PolitenessLevel.Informal);

        Assert.Equal("Hi", result);
    }

    [Fact]
    public void Resolve_WithPoliteness_UsesBaseLanguageVariantForRegionRequest()
    {
        var text = new Dictionary<string, string>
        {
            ["de@formal"] = "Guten Tag"
        };

        var result = LocalizedTextResolver.Resolve(
            text,
            requestedLanguage: "de-CH",
            defaultLanguage: "en",
            supportedLanguages: ["de", "en"],
            strictLocalization: false,
            politenessLevel: PolitenessLevel.Formal);

        Assert.Equal("Guten Tag", result);
    }

    [Fact]
    public void Resolve_WithPoliteness_FallsBackToNeutralLanguageEntryWhenVariantMissing()
    {
        var text = new Dictionary<string, string>
        {
            ["de"] = "Guten Tag"
        };

        var result = LocalizedTextResolver.Resolve(
            text,
            requestedLanguage: "de",
            defaultLanguage: "en",
            supportedLanguages: ["de", "en"],
            strictLocalization: false,
            politenessLevel: PolitenessLevel.Informal);

        Assert.Equal("Guten Tag", result);
    }
}
