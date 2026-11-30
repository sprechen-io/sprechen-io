namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormTranscriptParserTestCollection.Name)]
public sealed class FormTranscriptParserIntegerGroupingTests
{
    private readonly IFormTranscriptParser _parser = FormTranscriptParserTestFactory.Create();

    [Fact]
    public void TryParseInteger_ExtractsFirstNumber()
    {
        var outcome = _parser.ParseInteger("de", "abc 42 def");

        Assert.True(outcome.Success);
        Assert.Equal("42", outcome.CanonicalValue);
    }

    [Theory]
    [InlineData("minus 5", "-5")]
    [InlineData("minus fünf", "-5")]
    [InlineData("negativ 7", "-7")]
    [InlineData("negative 3", "-3")]
    [InlineData("-12", "-12")]
    public void TryParseInteger_WithLeadingNegativeSign_ReturnsNegativeValue(string input, string expected)
    {
        var outcome = _parser.ParseInteger("de", input);

        Assert.True(outcome.Success);
        Assert.Equal(expected, outcome.CanonicalValue);
    }

    [Theory]
    [InlineData("1.000", "1000")]
    [InlineData("1,000", "1000")]
    [InlineData("1.000.000", "1000000")]
    [InlineData("12.345", "12345")]
    public void TryParseInteger_WithThousandsSeparators_JoinsGroups(string input, string expected)
    {
        var outcome = _parser.ParseInteger("de", input);

        Assert.True(outcome.Success);
        Assert.Equal(expected, outcome.CanonicalValue);
    }

    [Fact]
    public void TryParseInteger_NegativeThousands_CombinesSignAndGrouping()
    {
        var outcome = _parser.ParseInteger("de", "minus 2.500");

        Assert.True(outcome.Success);
        Assert.Equal("-2500", outcome.CanonicalValue);
    }

    [Theory]
    [InlineData("abc 42 def", "42")]
    [InlineData("Personen eins", "1")]
    [InlineData("42 bitte", "42")]
    [InlineData("einhundertfünf", "105")]
    [InlineData("zweitausendvierzig", "2040")]
    [InlineData("minus dreißig", "-30")]
    [InlineData("9999", "9999")]
    [InlineData("neuntausendneunhundertneunundneunzig", "9999")]
    [InlineData("1.000", "1000")]
    [InlineData("minus 2.500", "-2500")]
    public void TryParseInteger_NumberWithNonNumericFiller_StillParses(string input, string expected)
    {
        var outcome = _parser.ParseInteger("de", input);

        Assert.True(outcome.Success);
        Assert.Equal(expected, outcome.CanonicalValue);
    }
}
