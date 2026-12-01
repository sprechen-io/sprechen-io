using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormSpokenDateTimeParserTestSetup;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

public sealed class FormLocalizedDateAndNumberParsingTests
{
    [Theory]
    [InlineData("de", "29.02.2024", "2024-02-29", null)]
    [InlineData("en", "the twenty ninth of February 2024", "2024-02-29", null)]
    [InlineData("fr", "le 29 février 2024", "2024-02-29", null)]
    [InlineData("es", "el 29 de febrero de 2024", "2024-02-29", null)]
    [InlineData("it", "il 29 febbraio 2024", "2024-02-29", null)]
    [InlineData("de", "29. Februar", null, FormTranscriptParseFailureCategory.InvalidCalendarDate)]
    [InlineData("en", "February twenty ninth", null, FormTranscriptParseFailureCategory.InvalidCalendarDate)]
    [InlineData("fr", "le 29 février", null, FormTranscriptParseFailureCategory.InvalidCalendarDate)]
    [InlineData("es", "el 0 de mayo de 2024", null, FormTranscriptParseFailureCategory.InvalidCalendarDate)]
    [InlineData("it", "il 32 maggio 2024", null, FormTranscriptParseFailureCategory.InvalidCalendarDate)]
    [InlineData("en", "the 0 of May 2024", null, FormTranscriptParseFailureCategory.NotRecognized)]
    [InlineData("en", "the 32 of May 2024", null, FormTranscriptParseFailureCategory.NotRecognized)]
    [InlineData("en", "January eighth 1700", "1700-01-08", null)]
    [InlineData("de", "am achten Januar 1700", "1700-01-08", null)]
    [InlineData("fr", "le premier mai 1700", "1700-05-01", null)]
    [InlineData("en", "January eighth eighteen hundred", null, FormTranscriptParseFailureCategory.NotRecognized)]
    [InlineData("de", "achter Januar achtzehnhundert", null, FormTranscriptParseFailureCategory.NotRecognized)]
    [InlineData("en", "the of", null, FormTranscriptParseFailureCategory.NotRecognized)]
    [InlineData("es", "el de", null, FormTranscriptParseFailureCategory.NotRecognized)]
    public void ParseDate_PreservesCultureSpecificRecognitionAndCalendarResults(
        string language,
        string transcript,
        string? value,
        FormTranscriptParseFailureCategory? failure)
    {
        var outcome = CreateParser().ParseDate(language, transcript);

        Assert.Equal(failure is null, outcome.Success);
        Assert.Equal(value, outcome.CanonicalValue);
        Assert.Equal(failure, outcome.Failure?.Category);
        Assert.Null(outcome.AssumedInterpretation);
    }

    [Theory]
    [InlineData("hundert", true, 100)]
    [InlineData("tausend", true, 1000)]
    [InlineData("tausendhundert", true, 1100)]
    [InlineData("neunundneunzigtausendeinhundertdreiundzwanzig", true, 99123)]
    [InlineData("zwanzigtausendzehn", true, 20010)]
    [InlineData("zehnhundert", false, 0)]
    [InlineData("einhunderttausendtausend", false, 0)]
    [InlineData("dreiund", false, 0)]
    [InlineData("", false, 0)]
    public void TryParseGermanWord_PreservesCompositionAndFailureOutput(string token, bool success, int expected)
    {
        var lexicon = new FormTranscriptLexiconIndex(EmbeddedFormTranscriptLexiconProvider.Instance.GetLexicon());
        lexicon.TryGetNumberGrammar("de", out var grammar);
        var parser = new FormSpokenNumberWordParser(lexicon.GermanNumberWords, grammar);

        Assert.Equal(success, parser.TryParse(token, out var value));
        Assert.Equal(expected, value);
    }

    [Fact]
    public void NumberWordLexicon_ResolvesOverlappingAtomsAndScaleNamesInGrammarOrder()
    {
        var lexicon = new FormNumberWordLexicon
        {
            Units = new() { ["word"] = 1, ["hundred"] = 2 },
            Teens = new() { ["word"] = 11 },
            Tens = new() { ["word"] = 20 },
            Scales = new() { ["hundred"] = 100, ["other"] = 100, ["thousand"] = 1000 }
        };
        var german = new FormSpokenNumberWordParser(lexicon, new FormNumberGrammarLexicon());
        var english = new FormEnglishSpokenNumberWordParser(lexicon);

        Assert.Equal("hundred", german.HundredWord);
        Assert.True(german.TryParse("hundred", out var germanAtom));
        Assert.Equal(2, germanAtom);
        Assert.True(german.TryParse("wordthousandhundredword", out var germanCompound));
        Assert.Equal(20120, germanCompound);
        Assert.Equal(FormNumberWordResult.FromValue(11), english.ParseUtterance(["word"]));
        Assert.Equal(FormNumberWordResult.FromValue(2), english.ParseUtterance(["hundred"]));
        Assert.Equal(FormNumberWordResult.None, english.ParseUtterance(["other"]));

        var englishDate = new FormEnglishSpokenDateParser(
            () => new DateOnly(2026, 5, 19), lexicon, new HashSet<string>(), new FormOrdinalDayVocabulary());
        Assert.Equal("2026-01-11", englishDate.Parse("January word")?.CanonicalValue);
    }
}
