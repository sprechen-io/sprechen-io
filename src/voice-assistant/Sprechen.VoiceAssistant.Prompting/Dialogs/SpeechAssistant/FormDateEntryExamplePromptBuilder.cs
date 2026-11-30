using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Speech.App.Contracts.PromptTemplates;
using Sprechen.Speech.DialogRuntime.Contracts.Dialogs.SpeechAssistant;

namespace Sprechen.VoiceAssistant.Prompting.Dialogs.SpeechAssistant;

/// <summary>
/// Baut ein lokalisiertes Eingabebeispiel für den 8. Januar 1980. Deutsch und Englisch
/// verwenden ausgeschriebene Jahresformen aus <see cref="FormSpokenYearRenderer"/>,
/// Französisch, Spanisch und Italienisch ein Ziffernjahr. Derselbe Renderer wird beim
/// Vorlesen von Datumswerten verwendet. Die Katalogvorlage ergänzt den einleitenden Text.
/// </summary>
public static class FormDateEntryExamplePromptBuilder
{
    private static readonly FormPromptComposition PromptComposition = FormPromptComposition.Default;

    // Alle unterstützten Sprachen verwenden dasselbe Beispieldatum. Die Jahresform kommt aus
    // demselben Renderer wie die Datumsvorlesung.
    private const int ExampleYear = 1980;

    /// <summary>
    /// Liefert den Beispielsatz für den 8. Januar 1980 oder <c>null</c> für eine Sprache
    /// ohne Beispiel. Deutsch und Englisch erhalten eine ausgeschriebene Jahresform,
    /// Französisch, Spanisch und Italienisch ein Ziffernjahr.
    /// </summary>
    public static string? GetDateEntryExamplePhrase(string isoCode)
    {
        var year = FormSpokenYearRenderer.RenderSpokenYear(ExampleYear, isoCode);
        return FormPromptComposition.GetEntryExampleLanguagePrefix(isoCode) switch
        {
            "de" => $"achter Januar {year}",
            "en" => $"January eighth {year}",
            "fr" => $"le 8 janvier {year}",
            "es" => $"el 8 de enero de {year}",
            "it" => $"l'8 gennaio {year}",
            _ => null
        };
    }

    /// <summary>
    /// Rahmt den Beispielsatz als lokalisierte Ansage für das Datumsfeld ein. Ohne Sprachbeispiel
    /// wird <c>null</c> zurückgegeben.
    /// </summary>
    public static string? GetDateEntryExamplePrompt(
        FormContract contract,
        string isoCode,
        PolitenessLevel politenessLevel)
    {
        ArgumentNullException.ThrowIfNull(contract);

        return PromptComposition.ResolveEntryExamplePrompt(
            contract,
            FormDialogPromptIds.DateFieldEntryExample,
            isoCode,
            politenessLevel,
            GetDateEntryExamplePhrase(isoCode));
    }

    /// <summary>
    /// Formatiert den Hinweis auf ein vollständiges Datum mit demselben Satz im Parameter
    /// <c>{{example}}</c>, ohne selbst eine Reihenfolge der Datumsteile vorzuschreiben. Der
    /// Aufrufer steuert die einmalige Einführung beim ersten Datumsfeld. Ohne Sprachbeispiel bleibt
    /// der Rückgabewert <c>null</c>.
    /// </summary>
    public static string? GetDateEntryDecompositionHintPrompt(
        FormContract contract,
        string isoCode,
        PolitenessLevel politenessLevel)
    {
        ArgumentNullException.ThrowIfNull(contract);

        return PromptComposition.ResolveEntryExamplePrompt(
            contract,
            FormDialogPromptIds.DateFieldEntryDecompositionHint,
            isoCode,
            politenessLevel,
            GetDateEntryExamplePhrase(isoCode));
    }
}
