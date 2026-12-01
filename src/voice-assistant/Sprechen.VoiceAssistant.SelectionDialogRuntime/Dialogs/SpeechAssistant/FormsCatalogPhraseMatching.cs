using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.VoiceAssistant.SelectionDialogRuntime.Dialogs.SpeechAssistant;

/// <summary>
/// Liefert die sprachabhängigen Vergleichsformen für Befehlsphrasen, Präfixe und Zahlwörter.
/// </summary>
internal static class FormsCatalogPhraseMatching
{
    internal static IReadOnlyList<string> GetPhraseMatchingForms(
        string normalized,
        bool useGermanTransliteration)
    {
        if (!useGermanTransliteration)
        {
            return [normalized];
        }

        return new[]
        {
            normalized,
            GermanUmlautTransliterator.CollapseAsciiTransliterations(normalized)
        }
        .Distinct(StringComparer.Ordinal)
        .ToArray();
    }

    internal static bool UsesGermanTransliteration(FormsCatalog catalog, string isoCode)
        => UsesGermanTransliteration(CatalogPromptContext.CreateForCatalog(catalog), isoCode);

    internal static bool UsesGermanTransliteration(CatalogPromptContext promptContext, string isoCode)
    {
        var requestedLanguage = GetBaseLanguage(isoCode);
        if (promptContext.SupportedLanguages.Any(
                supported => string.Equals(
                    GetBaseLanguage(supported),
                    requestedLanguage,
                    StringComparison.OrdinalIgnoreCase)))
        {
            return string.Equals(requestedLanguage, "de", StringComparison.OrdinalIgnoreCase);
        }

        return string.Equals(
            GetBaseLanguage(promptContext.DefaultLanguage),
            "de",
            StringComparison.OrdinalIgnoreCase);
    }

    internal static bool MatchesUtterance(
        IReadOnlyList<string> inputForms,
        string utterance,
        bool useGermanTransliteration)
        => GetPhraseMatchingForms(utterance, useGermanTransliteration)
            .Any(pattern => inputForms.Any(input => TextNormalizer.MatchesAsWordOrPhrase(input, pattern)));

    private static string GetBaseLanguage(string languageTag)
    {
        var separatorIndex = languageTag.IndexOf('-', StringComparison.Ordinal);
        return separatorIndex <= 0 ? languageTag : languageTag[..separatorIndex];
    }
}
