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
    {
        yield return ["de", "okay"];
        yield return ["de", "nein"];
        yield return ["de", "wiederholen"];
        yield return ["en", "okay"];
        yield return ["en", "no"];
        yield return ["en", "repeat"];
        yield return ["fr", "oui"];
        yield return ["fr", "non"];
        yield return ["fr", "repeter"];
        yield return ["es", "si"];
        yield return ["es", "no"];
        yield return ["es", "repetir"];
        yield return ["it", "okay"];
        yield return ["it", "no"];
        yield return ["it", "ripeti"];
    }

    public static IEnumerable<object[]> EntryExecutableLocalizedTranscripts()
    {
        yield return ["de", "alle anwendungen"];
        yield return ["de", "suche nach katalog"];
        yield return ["de", "hilfe"];
        yield return ["de", "beschreibe katalog"];
        yield return ["de", "abbrechen"];
        yield return ["de", "sprache wechseln"];
        yield return ["de", "eins"];
        yield return ["en", "all applications"];
        yield return ["en", "search for catalog"];
        yield return ["en", "help"];
        yield return ["en", "describe catalog"];
        yield return ["en", "cancel"];
        yield return ["en", "change language"];
        yield return ["en", "one"];
        yield return ["fr", "toutes les applications"];
        yield return ["fr", "rechercher catalogue"];
        yield return ["fr", "aide"];
        yield return ["fr", "decris catalogue"];
        yield return ["fr", "annuler"];
        yield return ["fr", "changer de langue"];
        yield return ["fr", "un"];
        yield return ["es", "todas las aplicaciones"];
        yield return ["es", "buscar catalogo"];
        yield return ["es", "ayuda"];
        yield return ["es", "describe catalogo"];
        yield return ["es", "cancelar"];
        yield return ["es", "cambiar idioma"];
        yield return ["es", "uno"];
        yield return ["it", "tutte le applicazioni"];
        yield return ["it", "cerca catalogo"];
        yield return ["it", "aiuto"];
        yield return ["it", "descrivi catalogo"];
        yield return ["it", "annulla"];
        yield return ["it", "cambia lingua"];
        yield return ["it", "uno"];
    }
}
