namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

/// <summary>
/// Prüft eindeutige, geteilte und fremdsprachige Bestätigungswörter.
/// </summary>
[Collection(nameof(SessionEntryStrandedSpeakerTests))]
public sealed class SessionEntryStrandedSpeakerAffirmationTests
{
    [Theory]
    // Die gewöhnlichen Antworten behalten ihre Bedeutung.
    [InlineData("nein danke", YesNoClassification.No)]
    [InlineData("no grazie", YesNoClassification.No)]
    [InlineData("nein", YesNoClassification.No)]
    [InlineData("ja", YesNoClassification.Yes)]
    [InlineData("sì", YesNoClassification.Yes)]
    public void DieGewoehnlichenAntworten_BehaltenIhreBedeutung(string transcript, YesNoClassification expected)
    {
        var classification = new YesNoTranscriptClassifier()
            .Classify(VoiceInterfaceModelCatalog.SupportedLanguages, transcript);

        Assert.Equal(expected, classification);
    }

    [Theory]
    // Das geteilte si ohne Akzent darf weder Spanisch noch Italienisch allein auswählen.
    [InlineData("si", "es", "de")]
    [InlineData("si", "it", "de")]
    [InlineData("si", "es", "it")]
    public void EinJaOhneAkzent_EntscheidetKeineDerBeidenSprachen(
        string transcript, string askedIsoCode, string sessionIsoCode)
    {
        Assert.False(
            SessionEntryAnswerReader.AcceptsTheOfferedLanguage(transcript, askedIsoCode, sessionIsoCode),
            $"'{transcript}' hat die Sprosse '{askedIsoCode}' entschieden");
    }

    [Theory]
    // Das geteilte Ja behält auch die Sitzungssprache nicht; der Akzent allein genügt nicht.
    [InlineData("sì", "it")]
    [InlineData("sí", "es")]
    public void DasGeteilteJa_BehaeltAuchDieSitzungsspracheNicht(string transcript, string sessionIsoCode)
    {
        Assert.False(
            SessionEntryAnswerReader.AcceptsTheSessionLanguage(transcript, sessionIsoCode),
            $"'{transcript}' hat die Sitzungssprache '{sessionIsoCode}' entschieden");
    }

    [Theory]
    // Eindeutige Ja-Wörter und das passende Endonym können die Sitzungssprache behalten.
    [InlineData("ja", "de")]
    [InlineData("yes", "en")]
    [InlineData("oui", "fr")]
    [InlineData("italiano", "it")]
    [InlineData("español", "es")]
    public void DasEindeutigeJaUndDerName_BehaltenDieSitzungssprache(string transcript, string sessionIsoCode)
    {
        Assert.True(
            SessionEntryAnswerReader.AcceptsTheSessionLanguage(transcript, sessionIsoCode),
            $"'{transcript}' hat die Sitzungssprache '{sessionIsoCode}' nicht behalten");
    }

    [Theory]
    // Das eindeutige Ja der angebotenen Sprache nimmt ihr Angebot weiterhin an.
    [InlineData("ja", "de", "en")]
    [InlineData("yes", "en", "de")]
    [InlineData("oui", "fr", "de")]
    public void DasJaDerGefragtenSprache_EntscheidetIhreSprosse(
        string transcript, string askedIsoCode, string sessionIsoCode)
    {
        Assert.True(
            SessionEntryAnswerReader.AcceptsTheOfferedLanguage(transcript, askedIsoCode, sessionIsoCode));
        Assert.True(SessionEntryAnswerReader.AcceptsTheSessionLanguage(transcript, askedIsoCode));
    }

    [Theory]
    // Ein Ja aus einer anderen Sprache darf die aktuell angebotene Sprache nicht auswählen.
    [InlineData("oui", "en", "de")]
    [InlineData("ja", "en", "de")]
    [InlineData("ja", "it", "de")]
    [InlineData("yes", "fr", "de")]
    [InlineData("sì, grazie", "en", "de")]
    [InlineData("oui, merci", "es", "de")]
    public void EinFremdesJa_EntscheidetKeineSprosse(
        string transcript, string askedIsoCode, string sessionIsoCode)
    {
        Assert.False(
            SessionEntryAnswerReader.AcceptsTheOfferedLanguage(transcript, askedIsoCode, sessionIsoCode),
            $"'{transcript}' hat die Sprosse '{askedIsoCode}' entschieden");
    }

    [Theory]
    // Prüft fremdsprachige Ja-Wörter auch auf der ersten Stufe für die fünf aufgeführten Sprachen.
    [InlineData("de", "oui")]
    [InlineData("en", "oui")]
    [InlineData("fr", "ja")]
    [InlineData("es", "ja")]
    [InlineData("it", "oui")]
    public void EinFremdesJa_BehaeltDieSitzungssprucheNicht(string sessionIsoCode, string transcript)
    {
        Assert.False(SessionEntryAnswerReader.AcceptsTheSessionLanguage(transcript, sessionIsoCode));
    }

    [Theory]
    // Feste zustimmende Wendungen wie Ja, kein Problem dürfen nicht an der Verneinung scheitern.
    [InlineData("Ja, kein Problem")]
    [InlineData("Ja, keine Frage")]
    [InlineData("Ja, nicht schlecht")]
    public void EineZustimmungMitEinerFremdenVerneinungDarin_BleibtZustimmung(string transcript)
    {
        Assert.True(
            SessionEntryAnswerReader.AcceptsTheSessionLanguage(transcript, "de"),
            $"'{transcript}' wurde als Ablehnung gelesen");
    }
}
