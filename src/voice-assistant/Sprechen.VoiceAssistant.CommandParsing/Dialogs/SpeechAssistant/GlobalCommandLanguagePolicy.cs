namespace Sprechen.VoiceAssistant.CommandParsing.Dialogs.SpeechAssistant;

/// <summary>Legt gemeinsam fest, welche Sprachfassungen eines Befehls berücksichtigt werden.</summary>
/// <param name="SupportedLanguages">Unterstützte Sprachen in der bisherigen Katalogreihenfolge.</param>
/// <param name="DefaultLanguage">Standardsprache, falls sie im Modell angegeben ist.</param>
/// <param name="StrictLocalization">Legt fest, ob nur sprachlich zulässige Texte verwendet werden.</param>
public readonly record struct GlobalCommandLanguagePolicy(
    IReadOnlyList<string> SupportedLanguages,
    string? DefaultLanguage,
    bool StrictLocalization);
