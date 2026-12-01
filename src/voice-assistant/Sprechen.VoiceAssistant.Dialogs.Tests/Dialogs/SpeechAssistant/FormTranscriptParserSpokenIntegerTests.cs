namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormTranscriptParserTestCollection.Name)]
public sealed class FormTranscriptParserSpokenIntegerTests
{
    private readonly IFormTranscriptParser _parser = FormTranscriptParserTestFactory.Create();

    [Theory]
    [InlineData("One", "1")]
    [InlineData("party size two", "2")]
    [InlineData("Personen eins", "1")]
    public void TryParseInteger_ExtractsFirstSpokenNumberWord(string input, string expected)
    {
        var outcome = _parser.ParseInteger("de", input);

        Assert.True(outcome.Success);
        Assert.Equal(expected, outcome.CanonicalValue);
    }

    [Theory]
    [InlineData("zehn", "10")]
    [InlineData("dreiundzwanzig", "23")]
    [InlineData("einhundertfünf", "105")]
    [InlineData("zweitausendvierzig", "2040")]
    [InlineData("zwo", "2")]
    [InlineData("minus dreißig", "-30")]
    [InlineData("dreissig", "30")]
    [InlineData("minus zwo", "-2")]
    public void TryParseInteger_GermanNumberWords_ParseToValue(string input, string expected)
    {
        var outcome = _parser.ParseInteger("de", input);

        Assert.True(outcome.Success);
        Assert.Equal(expected, outcome.CanonicalValue);
    }

    [Theory]
    [InlineData("zero", "0")]
    [InlineData("nine", "9")]
    [InlineData("ten", "10")]
    [InlineData("nineteen", "19")]
    [InlineData("twenty", "20")]
    [InlineData("twenty three", "23")]
    [InlineData("twenty-three", "23")]
    [InlineData("ninety nine", "99")]
    [InlineData("one hundred", "100")]
    [InlineData("one hundred five", "105")]
    [InlineData("one hundred and five", "105")]
    [InlineData("nine hundred ninety nine", "999")]
    [InlineData("two thousand forty", "2040")]
    [InlineData("nine thousand nine hundred ninety nine", "9999")]
    [InlineData("minus thirty", "-30")]
    [InlineData("negative two", "-2")]
    public void TryParseInteger_EnglishNumberWords_ParseToValue(string input, string expected)
    {
        var outcome = _parser.ParseInteger("en", input);

        Assert.True(outcome.Success);
        Assert.Equal(expected, outcome.CanonicalValue);
    }
}
