namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

public static class FormsCatalogInitialTranscriptCases
{
    public static IEnumerable<object[]> InitialPhaseIntentCases()
    {
        yield return [FormsCatalogIntent.Unknown, false];
        yield return [FormsCatalogIntent.List, true];
        yield return [FormsCatalogIntent.Search, true];
        yield return [FormsCatalogIntent.SelectByName, false];
        yield return [FormsCatalogIntent.SelectByNumber, true];
        yield return [FormsCatalogIntent.Help, true];
        yield return [FormsCatalogIntent.Describe, true];
        yield return [FormsCatalogIntent.Repeat, false];
        yield return [FormsCatalogIntent.Cancel, true];
        yield return [FormsCatalogIntent.ChangeLanguage, true];
        yield return [FormsCatalogIntent.ConfirmYes, false];
        yield return [FormsCatalogIntent.ConfirmNo, false];
        yield return [FormsCatalogIntent.OpenCandidate, false];
    }

    public static IEnumerable<object[]> PhaseInvalidLocalizedTranscripts()
        => ToTranscriptRows(
        [
            ("de", ["okay", "nein", "wiederholen"]),
            ("en", ["okay", "no", "repeat"]),
            ("fr", ["oui", "non", "repeter"]),
            ("es", ["si", "no", "repetir"]),
            ("it", ["okay", "no", "ripeti"])
        ]);

    public static IEnumerable<object[]> EntryExecutableLocalizedTranscripts()
        => ToTranscriptRows(
        [
            ("de",
            [
                "alle anwendungen",
                "suche nach katalog",
                "hilfe",
                "beschreibe katalog",
                "abbrechen",
                "sprache wechseln",
                "eins"
            ]),
            ("en",
            [
                "all applications",
                "search for catalog",
                "help",
                "describe catalog",
                "cancel",
                "change language",
                "one"
            ]),
            ("fr",
            [
                "toutes les applications",
                "rechercher catalogue",
                "aide",
                "decris catalogue",
                "annuler",
                "changer de langue",
                "un"
            ]),
            ("es",
            [
                "todas las aplicaciones",
                "buscar catalogo",
                "ayuda",
                "describe catalogo",
                "cancelar",
                "cambiar idioma",
                "uno"
            ]),
            ("it",
            [
                "tutte le applicazioni",
                "cerca catalogo",
                "aiuto",
                "descrivi catalogo",
                "annulla",
                "cambia lingua",
                "uno"
            ])
        ]);

    private static IEnumerable<object[]> ToTranscriptRows((string Locale, string[] Transcripts)[] transcriptsByLocale)
        => transcriptsByLocale.SelectMany(
            static group => group.Transcripts,
            static (group, transcript) => new object[] { group.Locale, transcript });
}
