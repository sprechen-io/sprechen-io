using Sprechen.Speech.LanguageContracts;
using Sprechen.Speech.ModelRuntime.Services;
using Sprechen.VoiceAssistant.SelectionDialogRuntime.Dialogs.SpeechAssistant;

namespace Sprechen.Speech.TestDoubles;

/// <summary>
/// Uses the application's language names and supported languages in catalog parser tests.
/// </summary>
internal static class CatalogIntentParserFixtures
{
    private static readonly ILanguageCatalog LanguageCatalog = VoiceInterfaceLanguageCatalog.CreateDefault();

    public static LanguageChangeTargetResolver LanguageTargets { get; } = new(LanguageCatalog);

    public static IReadOnlyList<string> SupportedIsoCodes { get; } = Array.AsReadOnly(
        LanguageCatalog.SupportedLanguages.Select(static language => language.Value).ToArray());

    public static FormsCatalogIntentParser CreateParser()
        => new(new FormsCatalogPhraseMatcher(), new FormsCatalogValueMatcher(), LanguageTargets, LanguageCatalog);
}
