namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormTranscriptParserTestCollection.Name)]
public sealed class FormTranscriptParserPhoneticSpellingTests
{
    private readonly IFormTranscriptParser _parser = FormTranscriptParserTestFactory.Create();

    [Fact]
    public void TryParseSpelling_NatoAlphabet_ParsesLetters()
    {
        var outcome = _parser.ParseSpelling("de", "alpha bravo charlie");

        Assert.True(outcome.Success);
        Assert.Equal("abc", outcome.CanonicalValue);
    }

    [Fact]
    public void TryParseSpelling_GermanSpelling_ParsesLettersAndDigits()
    {
        var outcome = _parser.ParseSpelling("de", "a wie anton b wie berta drei");

        Assert.True(outcome.Success);
        Assert.Equal("ab3", outcome.CanonicalValue);
    }

    [Fact]
    public void TryParseSpelling_GermanSpelling_NonStandardClarifierWords_DiscardsClarifierAndKeepsLetter()
    {
        // Das Erläuterungswort nach „wie“ muss nicht im Buchstabieralphabet stehen; maßgeblich ist der vorangestellte Buchstabe.
        var outcome = _parser.ParseSpelling("de", "m wie marcus a wie anton r wie richard");

        Assert.True(outcome.Success);
        Assert.Equal("mar", outcome.CanonicalValue);
    }

    [Fact]
    public void TryParseSpelling_GermanSpelling_SingleNonStandardClarifierBlock_KeepsOnlyTheLetter()
    {
        var outcome = _parser.ParseSpelling("de", "m wie marcus");

        Assert.True(outcome.Success);
        Assert.Equal("m", outcome.CanonicalValue);
    }

    [Theory]
    [InlineData("fr", "b comme bravo", "b")]
    [InlineData("es", "b como bravo", "b")]
    [InlineData("it", "b come bravo", "b")]
    [InlineData("en", "b for bravo", "b")]
    public void TryParseSpelling_PerLanguageConnector_SkipsConnector(string isoCode, string transcript, string expectedValue)
    {
        var outcome = _parser.ParseSpelling(isoCode, transcript);

        Assert.True(outcome.Success);
        Assert.Equal(expectedValue, outcome.CanonicalValue);
    }

    [Fact]
    public void TryParseSpelling_ForeignConnectorWord_IsSpelledNotSkipped()
    {
        // „come“ verbindet im Italienischen Buchstabe und Erläuterung; im Deutschen bleibt es Teil des buchstabierten Werts.
        var germanOutcome = _parser.ParseSpelling("de", "b come berta");
        var italianOutcome = _parser.ParseSpelling("it", "b come berta");

        Assert.True(germanOutcome.Success);
        Assert.Equal("bcomeb", germanOutcome.CanonicalValue);
        Assert.True(italianOutcome.Success);
        Assert.Equal("b", italianOutcome.CanonicalValue);
    }

    [Fact]
    public void TryParseSpelling_OenormKonrad_ParsesLetters()
    {
        var outcome = _parser.ParseSpelling("de", "Emil Richard Ida Konrad");

        Assert.True(outcome.Success);
        Assert.Equal("erik", outcome.CanonicalValue);
    }
}
