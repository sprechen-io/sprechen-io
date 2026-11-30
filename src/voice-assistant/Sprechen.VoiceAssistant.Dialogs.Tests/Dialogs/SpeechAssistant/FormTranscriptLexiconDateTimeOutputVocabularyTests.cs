using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormTranscriptLexiconTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormTranscriptLexiconShapeTests))]
public sealed class FormTranscriptLexiconDateTimeOutputVocabularyTests
{
    [Fact]
    public void Lexicon_SpokenOrdinalDays_GermanAndFrenchDayOne_AreComplete()
    {
        var lexicon = DeserializeStrictly();

        // Für die deutsche Ausgabe stehen vollständige Ordinalwörter für die Tage 1 bis 31
        // in sprachüblicher Schreibweise, getrennt von Eingabestämmen und Endungen.
        Assert.True(
            lexicon.SpokenOrdinalDayByLanguage.TryGetValue("de", out var german),
            "spokenOrdinalDayByLanguage must carry the German written ordinal days.");
        Assert.Equal(31, german.Count);
        for (var day = 1; day <= 31; day++)
        {
            Assert.Contains(day, german.Keys);
        }
        Assert.Equal("erster", german[1]);
        Assert.Equal("fünfter", german[5]);
        Assert.Equal("zwölfter", german[12]);
        Assert.Equal("zwanzigster", german[20]);
        Assert.Equal("dreißigster", german[30]);
        Assert.Equal("einunddreißigster", german[31]);

        // Die französische Ausgabetabelle enthält nur die besondere Form 1er für den ersten Tag.
        Assert.True(
            lexicon.SpokenOrdinalDayByLanguage.TryGetValue("fr", out var french),
            "spokenOrdinalDayByLanguage must carry the French first-day form.");
        Assert.Equal(new Dictionary<int, string> { [1] = "1er" }, french);

        // Für Englisch, Spanisch und Italienisch sind hier keine eigenen Ordinalausgabe-Einträge vorgesehen.
        Assert.Equal(
            new[] { "de", "fr" },
            lexicon.SpokenOrdinalDayByLanguage.Keys.OrderBy(key => key, StringComparer.Ordinal));
    }

    [Fact]
    public void Lexicon_SpokenDateConnector_IsSpanishOnly()
    {
        var lexicon = DeserializeStrictly();

        // Nur die spanische Datumsausgabe hat in dieser Tabelle das Verbindungswort de.
        Assert.True(
            lexicon.SpokenDateConnectorByLanguage.TryGetValue("es", out var connector),
            "spokenDateConnectorByLanguage must carry the Spanish date connector.");
        Assert.Equal("de", connector);
        Assert.Equal(
            new[] { "es" },
            lexicon.SpokenDateConnectorByLanguage.Keys.OrderBy(key => key, StringComparer.Ordinal));
    }

    [Fact]
    public void Lexicon_SpokenTimeFormat_AllLanguages_AreCompleteByRole()
    {
        var lexicon = DeserializeStrictly();

        // Alle fünf vorgesehenen Sprachen benötigen Einträge für die Zeitausgabe.
        Assert.Equal(
            new[] { "de", "en", "es", "fr", "it" },
            lexicon.SpokenTimeFormatByLanguage.Keys.OrderBy(key => key, StringComparer.Ordinal));

        var german = lexicon.SpokenTimeFormatByLanguage["de"];
        Assert.Equal("Uhr", german.ClockMarker);
        Assert.Null(german.AnteMeridiem);
        Assert.Null(german.MinuteConnector);

        var english = lexicon.SpokenTimeFormatByLanguage["en"];
        Assert.Equal("AM", english.AnteMeridiem);
        Assert.Equal("PM", english.PostMeridiem);
        Assert.Null(english.ClockMarker);

        var french = lexicon.SpokenTimeFormatByLanguage["fr"];
        Assert.Equal("heure", french.HourWordSingular);
        Assert.Equal("heures", french.HourWordPlural);
        Assert.Null(french.MinuteConnector);

        var spanish = lexicon.SpokenTimeFormatByLanguage["es"];
        Assert.Equal("la", spanish.ArticleSingular);
        Assert.Equal("las", spanish.ArticlePlural);
        Assert.Equal("y", spanish.MinuteConnector);
        Assert.Null(spanish.OneOClockForm);

        var italian = lexicon.SpokenTimeFormatByLanguage["it"];
        Assert.Equal("le", italian.ArticlePlural);
        Assert.Equal("l'una", italian.OneOClockForm);
        Assert.Equal("e", italian.MinuteConnector);
        Assert.Null(italian.ArticleSingular);
    }
}
