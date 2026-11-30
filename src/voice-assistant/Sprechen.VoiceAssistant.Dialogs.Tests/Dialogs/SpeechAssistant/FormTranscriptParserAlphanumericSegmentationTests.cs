namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormTranscriptParserTestCollection.Name)]
public sealed class FormTranscriptParserAlphanumericSegmentationTests
{
    private readonly IFormTranscriptParser _parser = FormTranscriptParserTestFactory.Create();

    [Fact]
    public void ParseSpelling_Minus_EmitsHyphenUnchanged()
    {
        var outcome = _parser.ParseSpelling("de", "minus");

        Assert.True(outcome.Success);
        Assert.Equal("-", outcome.CanonicalValue);
    }

    [Fact]
    public void NormalizeCode_RemovesNonAlphanumericCharacters()
    {
        var normalized = _parser.NormalizeCode("AB-12 3");

        Assert.Equal("AB123", normalized);
    }

    [Fact]
    public void TryParseSpelling_MergedLetters_DecomposesToCharacters()
    {
        // Zusammengeschriebene Buchstaben müssen auch ohne trennende Leerzeichen verarbeitet werden.
        var outcome = _parser.ParseSpelling("de", "ABC");

        Assert.True(outcome.Success);
        Assert.Equal("abc", outcome.CanonicalValue);
    }

    [Fact]
    public void TryParseSpelling_MergedLettersAndDigits_Decomposes()
    {
        var outcome = _parser.ParseSpelling("de", "ABC 1 2 3");

        Assert.True(outcome.Success);
        Assert.Equal("abc123", outcome.CanonicalValue);
    }

    [Fact]
    public void TryParseSpelling_MixedAlphanumericRun_Decomposes()
    {
        var outcome = _parser.ParseSpelling("de", "AB12");

        Assert.True(outcome.Success);
        Assert.Equal("ab12", outcome.CanonicalValue);
    }

    [Fact]
    public void TryParseSpelling_RunTogetherToken_DecomposesInsteadOfRejecting()
    {
        // Ein unbekanntes Buchstabierwort bleibt als einzelne Buchstaben im Ergebnis erhalten.
        var outcome = _parser.ParseSpelling("de", "Emil Richard Ida Blubb");

        Assert.True(outcome.Success);
        Assert.Equal("eriblubb", outcome.CanonicalValue);
    }

    [Theory]
    [InlineData("ABC")]
    [InlineData("ABC 1 2 3")]
    [InlineData("AB12")]
    [InlineData("Emil Richard Ida Blubb")]
    [InlineData("hallo welt")]
    public void TryParseSpelling_AnyNonEmptyInput_NeverReturnsUnknownSpellingToken(string input)
    {
        // Diese alphanumerischen Beispiele dürfen nicht als unbekanntes Buchstabierwort scheitern.
        var outcome = _parser.ParseSpelling("de", input);

        Assert.True(outcome.Success);
        Assert.NotEqual(FormTranscriptParseFailureCategory.UnknownSpellingToken, outcome.Failure?.Category);
    }
}
