using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.Localization;

namespace Sprechen.Mda.Contracts.V1.Preflight;

/// <summary>
/// Prüft, ob Katalogtexte für jede unterstützte Sprache in formeller und informeller
/// Anrede auflösbar sind. Die konfigurierte Übersetzungsstrategie bestimmt zulässige Ersatzsprachen.
/// </summary>
internal sealed class CatalogLocalizationPreflightValidator
{
    internal readonly record struct LanguagePolicy(
        IReadOnlyList<string> SupportedLanguages,
        string DefaultLanguage,
        bool StrictLocalization);

    public void Validate(
        List<PreflightIssue> errors,
        IReadOnlyList<string> supportedLanguages,
        IReadOnlyDictionary<string, string> text,
        string path,
        string id)
    {
        Validate(
            errors,
            new(supportedLanguages, supportedLanguages.FirstOrDefault() ?? "en", StrictLocalization: true),
            text,
            path,
            id,
            PreflightCodes.ErrorLocalizationMissing);
    }

    public void Validate(
        List<PreflightIssue> issues,
        LanguagePolicy languagePolicy,
        IReadOnlyDictionary<string, string> text,
        string path,
        string id,
        string code)
    {
        foreach (var language in languagePolicy.SupportedLanguages)
        {
            var hasFormal = HasResolvedLocalization(text, language, languagePolicy, PolitenessLevel.Formal);
            var hasInformal = HasResolvedLocalization(text, language, languagePolicy, PolitenessLevel.Informal);

            if (hasFormal && hasInformal)
            {
                continue;
            }

            issues.Add(new PreflightIssue(
                Code: code,
                Message: BuildLocalizationMissingMessage(language, hasFormal, hasInformal),
                Path: path,
                Id: id));
        }
    }

    private static bool HasResolvedLocalization(
        IReadOnlyDictionary<string, string> text,
        string language,
        LanguagePolicy languagePolicy,
        PolitenessLevel politenessLevel)
    {
        return LocalizedTextResolver.TryResolve(
            text,
            requestedLanguage: language,
            languagePolicy.DefaultLanguage,
            languagePolicy.SupportedLanguages,
            languagePolicy.StrictLocalization,
            politenessLevel,
            out var resolved)
            && !string.IsNullOrWhiteSpace(resolved);
    }

    private static string BuildLocalizationMissingMessage(string language, bool hasFormal, bool hasInformal)
    {
        if (!hasFormal && !hasInformal)
        {
            return $"Missing localization for language '{language}'.";
        }

        if (!hasFormal)
        {
            return $"Missing formal localization for language '{language}'.";
        }

        return $"Missing informal localization for language '{language}'.";
    }
}
