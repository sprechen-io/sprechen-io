using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormTranscriptLexiconTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormTranscriptLexiconShapeTests))]
public sealed class FormTranscriptLexiconNumberVocabularyTests
{
    [Theory]
    [InlineData("fr")]
    [InlineData("es")]
    [InlineData("it")]
    public void Lexicon_DigitWordLanguages_HaveAsciiCleanUnitsZeroToNine(string isoCode)
    {
        var lexicon = DeserializeStrictly();

        Assert.True(lexicon.NumberWordsByLanguage.ContainsKey(isoCode));
        var units = lexicon.NumberWordsByLanguage[isoCode].Units;
        Assert.NotEmpty(units);
        Assert.All(units, entry =>
        {
            Assert.True(IsAsciiLower(entry.Key), $"'{entry.Key}' must be ASCII-folded lowercase.");
            Assert.InRange(entry.Value, 0, 9);
        });
        for (var digit = 0; digit <= 9; digit++)
        {
            Assert.Contains(digit, units.Values);
        }
    }

    private static bool IsAsciiLower(string value)
        => value.Length > 0 && value.All(c => (c is >= 'a' and <= 'z') || (c is >= '0' and <= '9'));

    [Fact]
    public void Lexicon_NumberGrammar_DeAndEn_ArePresent()
    {
        var lexicon = DeserializeStrictly();

        Assert.True(
            lexicon.NumberGrammarByLanguage.TryGetValue("de", out var german),
            "numberGrammarByLanguage must carry the German number grammar.");
        Assert.Equal("und", german.AndConnector);
        Assert.Equal(new[] { "dutzend", "dutzende" }, german.UnsupportedMagnitudeWords);
        Assert.Equal(new[] { "minus", "negativ" }, german.SignWords);

        Assert.True(
            lexicon.NumberGrammarByLanguage.TryGetValue("en", out var english),
            "numberGrammarByLanguage must carry the English number grammar.");
        Assert.Equal(new[] { "minus", "negative" }, english.SignWords);

        // Bausteine der Jahresausgabe: gebundenes „ein“ statt freiem „eins“,
        // Hunderter- und Tausenderwörter sowie englisches „oh“.
        Assert.Equal("ein", german.BoundOnePrefix);
        Assert.Equal("hundert", german.HundredWord);
        Assert.Equal("tausend", german.ThousandWord);
        Assert.Equal("oh", english.OhWord);
        Assert.Equal("hundred", english.HundredWord);
        Assert.Equal("thousand", english.ThousandWord);

        // Die Ausgabebausteine müssen denselben Zahlenwerten in den Eingabetabellen entsprechen.
        Assert.Equal(100, lexicon.NumberWordsByLanguage["de"].Scales[german.HundredWord!]);
        Assert.Equal(1000, lexicon.NumberWordsByLanguage["de"].Scales[german.ThousandWord!]);
        Assert.Equal(1, lexicon.NumberWordsByLanguage["de"].Units[german.BoundOnePrefix!]);
        Assert.Equal(100, lexicon.NumberWordsByLanguage["en"].Scales[english.HundredWord!]);
        Assert.Equal(1000, lexicon.NumberWordsByLanguage["en"].Scales[english.ThousandWord!]);

        // Die Zahlengrammatik ist hier auf Deutsch und Englisch begrenzt.
        Assert.Equal(
            new[] { "de", "en" },
            lexicon.NumberGrammarByLanguage.Keys.OrderBy(key => key, StringComparer.Ordinal));
    }
}
