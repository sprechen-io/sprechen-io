using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.VoiceAssistant.SelectionDialogRuntime.Dialogs.SpeechAssistant;

/// <summary>
/// Vergleicht normalisierte Eingaben mit modellierten Katalogphrasen.
/// </summary>
internal sealed class FormsCatalogPhraseMatcher : IFormsCatalogPhraseMatcher
{
    private readonly FormsCatalogIntentUtteranceResolver _utteranceResolver = new();

    public bool IsConfirmNo(
        FormsCatalog catalog,
        string normalized,
        string isoCode,
        PolitenessLevel politenessLevel)
        => MatchesPhraseIntent(catalog, normalized, isoCode, politenessLevel, CatalogVoiceIntentId.ConfirmNo);

    public bool IsConfirmYes(
        FormsCatalog catalog,
        string normalized,
        string isoCode,
        PolitenessLevel politenessLevel)
        => MatchesPhraseIntent(catalog, normalized, isoCode, politenessLevel, CatalogVoiceIntentId.ConfirmYes);

    public bool IsCancel(
        FormsCatalog catalog,
        string normalized,
        string isoCode,
        PolitenessLevel politenessLevel)
        => MatchesPhraseIntent(catalog, normalized, isoCode, politenessLevel, CatalogVoiceIntentId.Cancel);

    public bool IsChangeLanguage(
        FormsCatalog catalog,
        string normalized,
        string isoCode,
        PolitenessLevel politenessLevel)
        => MatchesPhraseIntent(catalog, normalized, isoCode, politenessLevel, CatalogVoiceIntentId.ChangeLanguage);

    public bool IsRepeat(
        FormsCatalog catalog,
        string normalized,
        string isoCode,
        PolitenessLevel politenessLevel)
        => MatchesPhraseIntent(catalog, normalized, isoCode, politenessLevel, CatalogVoiceIntentId.Repeat);

    public bool IsHelp(
        FormsCatalog catalog,
        string normalized,
        string isoCode,
        PolitenessLevel politenessLevel)
        => MatchesPhraseIntent(catalog, normalized, isoCode, politenessLevel, CatalogVoiceIntentId.Help);

    public bool IsList(
        FormsCatalog catalog,
        string normalized,
        string isoCode,
        PolitenessLevel politenessLevel)
        => MatchesPhraseIntent(catalog, normalized, isoCode, politenessLevel, CatalogVoiceIntentId.List);

    private bool MatchesPhraseIntent(
        FormsCatalog catalog,
        string normalized,
        string isoCode,
        PolitenessLevel politenessLevel,
        string intentId)
    {
        var useGermanTransliteration = FormsCatalogPhraseMatching.UsesGermanTransliteration(catalog, isoCode);
        var inputForms = FormsCatalogPhraseMatching.GetPhraseMatchingForms(normalized, useGermanTransliteration);
        return _utteranceResolver.GetUtterances(
                catalog,
                intentId,
                CatalogVoiceIntentMatchMode.Phrase,
                isoCode,
                politenessLevel)
            .Any(utterance => FormsCatalogPhraseMatching.MatchesUtterance(
                inputForms,
                utterance,
                useGermanTransliteration));
    }
}
