using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.Identifiers;
using CatalogUtterances = (string German, string English, string French, string Spanish, string Italian);

namespace Sprechen.Speech.TestDoubles;

public static class FormsCatalogIntentTestCatalog
{
    public static FormsCatalog Create()
    {
        return new FormsCatalog
        {
            SchemaVersion = "1",
            CatalogVersion = "1",
            SelectionDialog = CreateSelectionDialog(["de", "en", "fr", "es", "it"], IntentVariant.FormsCatalog),
            Applications =
            [
                new ApplicationDescriptor
                {
                    ApplicationId = "sample.catalog",
                    DisplayName = CreateText(("de", "Katalog"), ("en", "Catalog"), ("fr", "Catalogue"), ("es", "Catalogo"), ("it", "Catalogo")),
                    Description = CreateText(("de", "Katalog"), ("en", "Catalog"), ("fr", "Catalogue"), ("es", "Catalogo"), ("it", "Catalogo")),
                    SupportedLanguages = ["de", "en", "fr", "es", "it"],
                    DefaultLanguage = "de",
                    Forms =
                    [
                        new FormDescriptor
                        {
                            FormId = FormId.From("sample-form"),
                            DisplayName = CreateText(("de", "Formular"), ("en", "Form"), ("fr", "Formulaire"), ("es", "Formulario"), ("it", "Modulo")),
                            Description = CreateText(("de", "Formular"), ("en", "Form"), ("fr", "Formulaire"), ("es", "Formulario"), ("it", "Modulo")),
                            LatestContractVersion = "1",
                            AvailableContractVersions = ["1"]
                        }
                    ]
                }
            ]
        };
    }

    internal static ApplicationSelectionDialog CreateSelectionDialog(List<string> supportedLanguages, IntentVariant variant)
    {
        return new ApplicationSelectionDialog
        {
            SchemaVersion = "1",
            ModelVersion = "1",
            SelectionDialogId = "default.selectionDialog",
            SupportedLanguages = supportedLanguages,
            DefaultLanguage = "de",
            StrictLocalization = true,
            Intents = [.. CreateIntents(variant)],
            NumberWords = [.. CreateNumberWords()]
        };
    }

    public enum IntentVariant
    {
        FormsCatalog,
        SpeechAssistant
    }

    private static readonly CatalogUtterances[] ChangeLanguageUtterances =
    [
        ("sprache wechseln", "change language", "changer de langue", "cambiar idioma", "cambia lingua"),
        ("sprache andern", "switch language", "changer la langue", "cambiar lengua", "cambiare lingua"),
    ];

    // The positions of the variant rows are part of the selection dialog fixture.
    private static readonly (string IntentId, string MatchMode, IntentVariant? Variant, CatalogUtterances[] Utterances)[] IntentGroups =
    [
        (CatalogVoiceIntentId.ConfirmYes, CatalogVoiceIntentMatchMode.Phrase, null,
        [
            ("ja", "yes", "oui", "si", "si"),
            ("jawohl", "yeah", "oui bien sur", "claro", "certo"),
            ("genau", "correct", "exact", "correcto", "corretto"),
            ("richtig", "right", "correct", "es correcto", "giusto"),
            ("korrekt", "sure", "bien sur", "claro que si", "certamente"),
            ("ok", "ok", "ok", "ok", "ok"),
            ("okay", "okay", "daccord", "vale", "okay"),
        ]),
        (CatalogVoiceIntentId.ConfirmNo, CatalogVoiceIntentMatchMode.Phrase, null,
        [
            ("nein", "no", "non", "no", "no"),
            ("ne", "nope", "non merci", "para nada", "nope"),
            ("falsch", "wrong", "faux", "incorrecto", "sbagliato"),
            ("nicht richtig", "incorrect", "pas correct", "no es correcto", "non corretto"),
        ]),
        (CatalogVoiceIntentId.Cancel, CatalogVoiceIntentMatchMode.Phrase, null,
        [
            ("abbrechen", "cancel", "annuler", "cancelar", "annulla"),
            ("zurueck", "back", "retour", "atras", "indietro"),
            ("beenden", "quit", "quitter", "terminar", "esci"),
            ("stopp", "stop", "stop", "stop", "stop"),
        ]),
        (CatalogVoiceIntentId.ChangeLanguage, CatalogVoiceIntentMatchMode.Phrase, null, ChangeLanguageUtterances),
        (CatalogVoiceIntentId.ChangeLanguage, CatalogVoiceIntentMatchMode.Prefix, null, ChangeLanguageUtterances),
        (CatalogVoiceIntentId.Repeat, CatalogVoiceIntentMatchMode.Phrase, null,
        [
            ("wiederholen", "repeat", "repeter", "repetir", "ripeti"),
            ("nochmal", "again", "encore", "otra vez", "di nuovo"),
            ("wie bitte", "pardon", "comment", "como dices", "come hai detto"),
        ]),
        (CatalogVoiceIntentId.Repeat, CatalogVoiceIntentMatchMode.Phrase, IntentVariant.FormsCatalog,
        [
            ("wiederhole", "repeat that", "repete", "repite", "ripetilo"),
            ("noch mal", "once more", "encore une fois", "una vez mas", "ancora una volta"),
            ("wie war das", "what was that", "cetait quoi", "que era eso", "comera"),
        ]),
        (CatalogVoiceIntentId.Help, CatalogVoiceIntentMatchMode.Phrase, null,
        [
            ("hilfe", "help", "aide", "ayuda", "aiuto"),
            ("was kann ich", "what can i", "que puis je dire", "que puedo decir", "cosa posso dire"),
            ("optionen", "options", "options", "opciones", "opzioni"),
        ]),
        (CatalogVoiceIntentId.List, CatalogVoiceIntentMatchMode.Phrase, null,
        [
            ("alle anwendungen", "all applications", "toutes les applications", "todas las aplicaciones", "tutte le applicazioni"),
            ("was gibt es", "what is available", "quest ce qui est disponible", "que hay disponible", "cosa e disponibile"),
            ("zeige mir", "show me", "montre moi", "muestrame", "mostrami"),
            ("liste", "list", "liste", "lista", "lista"),
            ("welche anwendungen gibt es", "which applications are there", "quelles applications existent", "que aplicaciones hay", "quali applicazioni ci sono"),
            ("uebersicht", "overview", "vue densemble", "vision general", "panoramica"),
        ]),
        (CatalogVoiceIntentId.List, CatalogVoiceIntentMatchMode.Phrase, IntentVariant.FormsCatalog,
        [
            ("welche anwendung gibt es", "which application is there", "quelle application existe", "que aplicacion hay", "quale applicazione c e"),
            ("die anwendungen", "the applications", "les applications", "las aplicaciones", "le applicazioni"),
            ("die anwendung", "the app", "lapplication", "la aplicacion", "lapplicazione"),
        ]),
        (CatalogVoiceIntentId.SelectByNumber, CatalogVoiceIntentMatchMode.Prefix, null,
        [
            ("nummer", "number", "numero", "numero", "numero"),
        ]),
        (CatalogVoiceIntentId.OpenCandidate, CatalogVoiceIntentMatchMode.Prefix, IntentVariant.SpeechAssistant,
        [
            ("öffnen sie", "open", "ouvrez", "abra", "apra"),
        ]),
        (CatalogVoiceIntentId.Search, CatalogVoiceIntentMatchMode.Prefix, null,
        [
            ("suche nach", "search for", "rechercher", "buscar", "cerca"),
            ("suche", "search", "cherche", "busca", "cerca"),
            ("finde", "find", "trouve", "encuentra", "trova"),
            ("such", "look for", "cherche", "busca", "cerca"),
        ]),
        (CatalogVoiceIntentId.Describe, CatalogVoiceIntentMatchMode.Prefix, null,
        [
            ("beschreibe", "describe", "decris", "describe", "descrivi"),
            ("was ist", "what is", "quest ce que cest", "que es", "che cos e"),
            ("erklaere", "explain", "explique", "explica", "spiega"),
        ]),
    ];

    private static readonly (int Value, CatalogUtterances Utterances)[] NumberWords =
    [
        (1, ("eins", "one", "un", "uno", "uno")),
        (1, ("erste", "first", "premier", "primero", "primo")),
        (2, ("zwei", "two", "deux", "dos", "due")),
        (2, ("zweite", "second", "deuxieme", "segundo", "secondo")),
        (3, ("drei", "three", "trois", "tres", "tre")),
        (3, ("dritte", "third", "troisieme", "tercero", "terzo")),
        (4, ("vier", "four", "quatre", "cuatro", "quattro")),
        (4, ("vierte", "fourth", "quatrieme", "cuarto", "quarto")),
        (5, ("funf", "five", "cinq", "cinco", "cinque")),
        (5, ("fuenf", "five", "cinq", "cinco", "cinque")),
        (5, ("funfte", "fifth", "cinquieme", "quinto", "quinto")),
        (5, ("fuenfte", "fifth", "cinquieme", "quinto", "quinto")),
        (6, ("sechs", "six", "six", "seis", "sei")),
        (6, ("sechste", "sixth", "sixieme", "sexto", "sesto")),
        (7, ("sieben", "seven", "sept", "siete", "sette")),
        (7, ("siebte", "seventh", "septieme", "septimo", "settimo")),
        (8, ("acht", "eight", "huit", "ocho", "otto")),
        (8, ("achte", "eighth", "huitieme", "octavo", "ottavo")),
        (9, ("neun", "nine", "neuf", "nueve", "nove")),
        (9, ("neunte", "ninth", "neuvieme", "noveno", "nono")),
        (10, ("zehn", "ten", "dix", "diez", "dieci")),
        (10, ("zehnte", "tenth", "dixieme", "decimo", "decimo")),
    ];

    public static IEnumerable<CatalogVoiceIntent> CreateIntents(IntentVariant variant)
    {
        foreach (var (intentId, matchMode, requiredVariant, utterances) in IntentGroups)
        {
            if (requiredVariant is not null && requiredVariant != variant)
            {
                continue;
            }

            foreach (var words in utterances)
            {
                yield return new CatalogVoiceIntent
                {
                    IntentId = intentId,
                    MatchMode = matchMode,
                    Utterances = [CreateText(words)]
                };
            }
        }
    }

    public static CatalogVoiceNumberWord[] CreateNumberWords()
        => NumberWords.Select(static word => new CatalogVoiceNumberWord
        {
            Value = word.Value,
            Utterances = [CreateText(word.Utterances)]
        }).ToArray();

    private static LocalizedText CreateText(CatalogUtterances words)
        => CreateText(("de", words.German), ("en", words.English), ("fr", words.French),
            ("es", words.Spanish), ("it", words.Italian));

    private static LocalizedText CreateText(params (string Language, string Value)[] values)
    {
        var text = new LocalizedText();
        foreach (var (language, value) in values)
        {
            text[language] = value;
        }

        return text;
    }
}
