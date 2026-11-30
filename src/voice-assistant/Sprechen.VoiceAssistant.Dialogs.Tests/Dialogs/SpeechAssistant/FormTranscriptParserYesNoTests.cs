namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormTranscriptParserTestCollection.Name)]
public sealed class FormTranscriptParserYesNoTests
{
    private readonly IFormTranscriptParser _parser = FormTranscriptParserTestFactory.Create();

    [Theory]
    [InlineData("de", "ja", true)]
    [InlineData("de", "nein", false)]
    [InlineData("en", "yes", true)]
    [InlineData("en", "no", false)]
    public void ParseYesNo_ParsesExpectedValues(string isoCode, string input, bool expected)
    {
        var outcome = _parser.ParseYesNo(isoCode, input);

        Assert.True(outcome.Success);
        Assert.Equal(expected ? "true" : "false", outcome.CanonicalValue);
    }

    [Theory]
    [InlineData("Nein, das stimmt nicht", "false")]
    [InlineData("nicht richtig", "false")]
    [InlineData("das ist falsch", "false")]
    [InlineData("nee", "false")]
    [InlineData("nö", "false")]
    [InlineData("ja", "true")]
    [InlineData("ja genau", "true")]
    [InlineData("stimmt", "true")]
    [InlineData("richtig", "true")]
    [InlineData("ja nein", null)]
    [InlineData("ja ja, stimmt nicht", null)]
    [InlineData("Das ist nicht korrekt", null)]
    [InlineData("nicht korrekt", null)]
    [InlineData("nicht ok", null)]
    [InlineData("nicht okay", null)]
    [InlineData("nicht ganz richtig", null)]
    public void ParseYesNo_GermanNegations_NeverReturnTrue(string input, string? expectedCanonicalValue)
    {
        var outcome = _parser.ParseYesNo("de", input);

        if (expectedCanonicalValue is null)
        {
            Assert.False(outcome.Success);
            Assert.Null(outcome.CanonicalValue);
            Assert.NotNull(outcome.Failure);
            Assert.Equal(FormTranscriptParseFailureCategory.AmbiguousYesNo, outcome.Failure!.Category);
        }
        else
        {
            Assert.True(outcome.Success);
            Assert.Equal(expectedCanonicalValue, outcome.CanonicalValue);
        }
    }
}
