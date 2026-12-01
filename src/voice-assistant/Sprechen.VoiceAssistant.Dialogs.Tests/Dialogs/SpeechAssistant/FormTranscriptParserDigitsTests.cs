namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormTranscriptParserTestCollection.Name)]
public sealed class FormTranscriptParserDigitsTests
{
    private readonly IFormTranscriptParser _parser = FormTranscriptParserTestFactory.Create();

    [Fact]
    public void ParseDigits_ParsesSpokenDigits()
    {
        var outcome = _parser.ParseDigits("de", "eins zwei drei");
        Assert.True(outcome.Success);
        Assert.Equal("123", outcome.CanonicalValue);
    }

    [Fact]
    public void ParseDigits_WithZwo_MapsToTwo()
    {
        var outcome = _parser.ParseDigits("de", "zwo acht");
        Assert.True(outcome.Success);
        Assert.Equal("28", outcome.CanonicalValue);
    }

    [Fact]
    public void ParseDigits_WithFillerBetweenDigits_SkipsFillerAndKeepsDigits()
    {
        // „minus“ zwischen Einzelziffern wird hier übersprungen; der Test erwartet keine negative Zahl.
        var outcome = _parser.ParseDigits("de", "eins minus zwei");

        Assert.True(outcome.Success);
        Assert.Equal("12", outcome.CanonicalValue);
    }

    [Fact]
    public void ParseDigits_WithNoDigitTokens_ReturnsFalse()
    {
        var outcome = _parser.ParseDigits("de", "alpha bravo");

        Assert.False(outcome.Success);
        Assert.Null(outcome.CanonicalValue);
    }

    [Fact]
    public void ParseDigits_WithNoiseToken_ParsesSpokenDigits()
    {
        var outcome = _parser.ParseDigits("de", "eins bitte zwei");
        Assert.True(outcome.Success);
        Assert.Equal("12", outcome.CanonicalValue);
    }

    [Fact]
    public void ParseDigits_WithFillerToken_ToleratesItAndKeepsDigits()
    {
        // Unbekannte Wörter zwischen erkannten Ziffern dürfen die Ziffernfolge nicht verwerfen.
        var outcome = _parser.ParseDigits("de", "eins alpha zwei");
        Assert.True(outcome.Success);
        Assert.Equal("12", outcome.CanonicalValue);
    }

    [Theory]
    // Ohne erkannte Ziffer bleibt das Ergebnis erfolglos und ohne Wert.
    [InlineData("foo bar baz")]
    [InlineData("alpha bravo charlie")]
    public void ParseDigits_WithNoDigitAtAll_ReturnsFalse(string input)
    {
        var outcome = _parser.ParseDigits("de", input);
        Assert.False(outcome.Success);
        Assert.Null(outcome.CanonicalValue);
    }

    [Theory]
    [InlineData("fr", "merci huit", "8")]
    [InlineData("es", "gracias cinco", "5")]
    [InlineData("it", "grazie sette", "7")]
    [InlineData("en", "please five", "5")]
    public void ParseDigits_PerLanguageFiller_ParsesSpokenDigit(string isoCode, string transcript, string expectedDigits)
    {
        var outcome = _parser.ParseDigits(isoCode, transcript);

        Assert.True(outcome.Success);
        Assert.Equal(expectedDigits, outcome.CanonicalValue);
    }
}
