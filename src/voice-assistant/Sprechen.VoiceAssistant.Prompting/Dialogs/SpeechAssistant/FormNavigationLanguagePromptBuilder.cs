using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.FormContracts;

namespace Sprechen.VoiceAssistant.Prompting.Dialogs.SpeechAssistant;

/// <summary>
/// Formatiert Rückfragen und Rückmeldungen zum Sprachwechsel anhand der verfügbaren Sprachen und
/// der benannten Auswahl, ohne die Sitzungssprache selbst zu ändern.
/// </summary>
public static class FormNavigationLanguagePromptBuilder
{
    internal static string GetMissingArgumentPrompt(string isoCode, string supportedLanguages)
        => LanguageChangePromptText.GetMissingArgumentPrompt(isoCode, supportedLanguages);

    internal static string GetUnsupportedPrompt(string isoCode, string supportedLanguages)
        => LanguageChangePromptText.GetUnsupportedPrompt(isoCode, supportedLanguages);

    internal static string GetAlreadySelectedPrompt(string isoCode, string languageName)
        => LanguageChangePromptText.GetAlreadySelectedPrompt(isoCode, languageName);

    internal static string GetConfirmationPrompt(string isoCode, string languageName)
        => LanguageChangePromptText.GetConfirmationPrompt(isoCode, languageName);

    public static string GetMissingArgumentPrompt(
        FormContract contract,
        string isoCode,
        string supportedLanguages,
        PolitenessLevel politenessLevel)
    {
        ArgumentNullException.ThrowIfNull(contract);

        return LanguageChangePromptText.GetMissingArgumentPrompt(isoCode, supportedLanguages, politenessLevel, contract);
    }

    public static string GetUnsupportedPrompt(
        FormContract contract,
        string isoCode,
        string supportedLanguages,
        PolitenessLevel politenessLevel)
    {
        ArgumentNullException.ThrowIfNull(contract);

        return LanguageChangePromptText.GetUnsupportedPrompt(isoCode, supportedLanguages, politenessLevel, contract);
    }

    public static string GetAlreadySelectedPrompt(
        FormContract contract,
        string isoCode,
        string languageName,
        PolitenessLevel politenessLevel)
    {
        ArgumentNullException.ThrowIfNull(contract);

        return LanguageChangePromptText.GetAlreadySelectedPrompt(isoCode, languageName, politenessLevel, contract);
    }

    public static string GetConfirmationPrompt(
        FormContract contract,
        string isoCode,
        string languageName,
        PolitenessLevel politenessLevel)
    {
        ArgumentNullException.ThrowIfNull(contract);

        return LanguageChangePromptText.GetConfirmationPrompt(isoCode, languageName, politenessLevel, contract);
    }
}
