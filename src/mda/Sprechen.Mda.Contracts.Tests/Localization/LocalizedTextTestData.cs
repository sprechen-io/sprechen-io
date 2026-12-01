using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.Localization;

namespace Sprechen.Mda.Contracts.Tests.Localization;

internal sealed class LocalizedTextTestData(
    IReadOnlyDictionary<string, string> text,
    string requestedLanguage,
    string defaultLanguage,
    IReadOnlyList<string> supportedLanguages,
    bool strictLocalization,
    PolitenessLevel politenessLevel)
{
    internal static LocalizedTextTestData GermanAndEnglishGreetings(string requestedLanguage) => new(
        new Dictionary<string, string> { ["de"] = "Hallo", ["en"] = "Hello" },
        requestedLanguage,
        defaultLanguage: "de",
        supportedLanguages: ["de", "en"],
        strictLocalization: false,
        politenessLevel: PolitenessLevel.Formal);

    internal static LocalizedTextTestData SwissGermanRequest(bool strictLocalization) => new(
        new Dictionary<string, string> { ["de"] = "Hallo" },
        requestedLanguage: "de-CH",
        defaultLanguage: "en",
        supportedLanguages: ["de", "en"],
        strictLocalization: strictLocalization,
        politenessLevel: PolitenessLevel.Formal);

    internal static LocalizedTextTestData StrictFrenchRequest(IReadOnlyDictionary<string, string> text) => new(
        text,
        requestedLanguage: "fr",
        defaultLanguage: "en",
        supportedLanguages: ["en"],
        strictLocalization: true,
        politenessLevel: PolitenessLevel.Formal);

    internal string Resolve() => Resolve(LocalizedTextResolver.Resolve);

    internal string Resolve(ResolveText resolve) => resolve(
        text, requestedLanguage, defaultLanguage, supportedLanguages, strictLocalization, politenessLevel);

    internal bool TryResolve(TryResolveText resolve, out string resolved) => resolve(
        text, requestedLanguage, defaultLanguage, supportedLanguages, strictLocalization, politenessLevel, out resolved);

    internal delegate string ResolveText(
        IReadOnlyDictionary<string, string> text,
        string requestedLanguage,
        string defaultLanguage,
        IReadOnlyList<string> supportedLanguages,
        bool strictLocalization,
        PolitenessLevel politenessLevel);

    internal delegate bool TryResolveText(
        IReadOnlyDictionary<string, string> text,
        string requestedLanguage,
        string defaultLanguage,
        IReadOnlyList<string> supportedLanguages,
        bool strictLocalization,
        PolitenessLevel politenessLevel,
        out string resolved);
}
