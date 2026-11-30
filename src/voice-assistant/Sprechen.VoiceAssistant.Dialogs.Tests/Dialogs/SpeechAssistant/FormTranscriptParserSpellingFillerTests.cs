namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormTranscriptParserTestCollection.Name)]
public sealed class FormTranscriptParserSpellingFillerTests
{
    private readonly IFormTranscriptParser _parser = FormTranscriptParserTestFactory.Create();

    [Theory]
    [InlineData("a b c bitte")]
    [InlineData("a b c danke")]
    [InlineData("a b c gerne")]
    public void TryParseSpelling_WithTrailingPoliteness_StripsIt(string input)
    {
        var outcome = _parser.ParseSpelling("de", input);

        Assert.True(outcome.Success);
        Assert.Equal("abc", outcome.CanonicalValue);
    }

    [Theory]
    [InlineData("fr", "merci alpha bravo charlie", "abc")]
    [InlineData("es", "gracias alpha bravo charlie", "abc")]
    [InlineData("it", "grazie alpha bravo charlie", "abc")]
    public void TryParseSpelling_PerLanguageFiller_StripsIt(string isoCode, string transcript, string expectedValue)
    {
        var outcome = _parser.ParseSpelling(isoCode, transcript);

        Assert.True(outcome.Success);
        Assert.Equal(expectedValue, outcome.CanonicalValue);
    }

    [Fact]
    public void TryParseSpelling_ForeignFiller_IsDecomposedNotStripped()
    {
        // Das deutsche „bitte“ bleibt beim französischen Buchstabieren Teil des Werts; anders als beim Ziffernparser werden seine Buchstaben erhalten.
        var outcome = _parser.ParseSpelling("fr", "bitte alpha bravo");

        Assert.True(outcome.Success);
        Assert.Equal("bitteab", outcome.CanonicalValue);
    }
}
