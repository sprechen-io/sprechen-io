using System.Globalization;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.VoiceAssistant.SelectionDialogRuntime.Dialogs.SpeechAssistant;

/// <summary>
/// Extrahiert Werte nach modellierten Katalogpräfixen und erkennt Auswahlnummern.
/// </summary>
internal sealed class FormsCatalogValueMatcher : IFormsCatalogValueMatcher
{
    private readonly FormsCatalogIntentUtteranceResolver _utteranceResolver = new();

    public string? TryExtractChangeLanguageTarget(
        FormsCatalog catalog,
        string normalized,
        string isoCode,
        PolitenessLevel politenessLevel)
        => TryExtractPrefixedValue(
            catalog,
            normalized,
            isoCode,
            politenessLevel,
            CatalogVoiceIntentId.ChangeLanguage);

    public string? TryExtractSearchQuery(
        FormsCatalog catalog,
        string normalized,
        string isoCode,
        PolitenessLevel politenessLevel)
        => TryExtractPrefixedValue(catalog, normalized, isoCode, politenessLevel, CatalogVoiceIntentId.Search);

    public string? TryExtractDescribeTarget(
        FormsCatalog catalog,
        string normalized,
        string isoCode,
        PolitenessLevel politenessLevel)
        => TryExtractPrefixedValue(catalog, normalized, isoCode, politenessLevel, CatalogVoiceIntentId.Describe);

    public string? TryExtractOpenCandidateTarget(
        FormsCatalog catalog,
        string normalized,
        string isoCode,
        PolitenessLevel politenessLevel)
        => TryExtractPrefixedValue(
            catalog,
            normalized,
            isoCode,
            politenessLevel,
            CatalogVoiceIntentId.OpenCandidate);

    public int? TryExtractNumber(
        FormsCatalog catalog,
        string normalized,
        string isoCode,
        PolitenessLevel politenessLevel)
    {
        if (int.TryParse(normalized, NumberStyles.Integer, CultureInfo.InvariantCulture, out var directNumber) && directNumber > 0)
        {
            return directNumber;
        }

        var prefixedNumber = TryExtractNumberFromNumberPrefix(
            catalog,
            normalized,
            isoCode,
            politenessLevel);
        if (prefixedNumber.HasValue)
        {
            return prefixedNumber.Value;
        }

        return TryExtractNumberWordValue(catalog, normalized, isoCode, politenessLevel);
    }

    private string? TryExtractPrefixedValue(
        FormsCatalog catalog,
        string normalized,
        string isoCode,
        PolitenessLevel politenessLevel,
        string intentId)
    {
        var useGermanTransliteration = FormsCatalogPhraseMatching.UsesGermanTransliteration(catalog, isoCode);
        var inputForms = FormsCatalogPhraseMatching.GetPhraseMatchingForms(normalized, useGermanTransliteration);
        var prefixes = _utteranceResolver.GetUtterances(
            catalog,
            intentId,
            CatalogVoiceIntentMatchMode.Prefix,
            isoCode,
            politenessLevel);

        foreach (var input in inputForms)
        {
            foreach (var prefix in prefixes.SelectMany(
                         value => FormsCatalogPhraseMatching.GetPhraseMatchingForms(value, useGermanTransliteration)))
            {
                if (!StartsWithPhraseBoundary(input, prefix))
                {
                    continue;
                }

                var remainder = input[prefix.Length..].Trim();
                if (!string.IsNullOrWhiteSpace(remainder))
                {
                    return remainder;
                }
            }
        }

        return null;
    }

    private int? TryExtractNumberWordValue(
        FormsCatalog catalog,
        string normalized,
        string isoCode,
        PolitenessLevel politenessLevel)
    {
        var promptContext = CatalogPromptContext.CreateForCatalog(catalog);
        var useGermanTransliteration = FormsCatalogPhraseMatching.UsesGermanTransliteration(promptContext, isoCode);
        var inputForms = FormsCatalogPhraseMatching.GetPhraseMatchingForms(normalized, useGermanTransliteration);
        var numberWords = catalog.SelectionDialog.NumberWords;
        if (numberWords is null)
        {
            return null;
        }

        foreach (var numberWord in numberWords)
        {
            foreach (var utterance in _utteranceResolver.ResolveLocalizedTexts(
                         numberWord.Utterances,
                         promptContext,
                         isoCode,
                         politenessLevel))
            {
                if (FormsCatalogPhraseMatching.MatchesUtterance(inputForms, utterance, useGermanTransliteration))
                {
                    return numberWord.Value;
                }
            }
        }

        return null;
    }

    private int? TryExtractNumberFromNumberPrefix(
        FormsCatalog catalog,
        string normalized,
        string isoCode,
        PolitenessLevel politenessLevel)
    {
        var remainder = TryExtractPrefixedValue(
            catalog,
            normalized,
            isoCode,
            politenessLevel,
            CatalogVoiceIntentId.SelectByNumber);
        if (string.IsNullOrWhiteSpace(remainder))
        {
            return null;
        }

        if (int.TryParse(remainder, NumberStyles.Integer, CultureInfo.InvariantCulture, out var directNumber) && directNumber > 0)
        {
            return directNumber;
        }

        return TryExtractNumberWordValue(catalog, remainder, isoCode, politenessLevel);
    }

    private static bool StartsWithPhraseBoundary(string input, string prefix)
        => input.StartsWith(prefix, StringComparison.Ordinal)
           && (input.Length == prefix.Length || input[prefix.Length] == ' ');
}
