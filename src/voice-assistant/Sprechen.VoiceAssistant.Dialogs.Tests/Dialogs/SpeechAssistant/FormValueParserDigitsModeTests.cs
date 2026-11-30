using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormValueParserTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormValueParserTests))]
public sealed class FormValueParserDigitsModeTests
{
    [Fact]
    public void TryParseInput_WithDigitsPreferredMode_String_ReturnsDigits()
    {
        AssertDigitsParse("de", ValueTypeKinds.String, "eins zwei drei", "123", codeStyle: true);
    }

    [Fact]
    public void TryParseInput_WithDigitsPreferredMode_Integer_ReturnsIntegerText()
    {
        AssertDigitsParse("de", ValueTypeKinds.Integer, "eins zwei drei", "123");
    }

    [Fact]
    public void TryParseInput_WithDigitsPreferredMode_EnglishDigitWords_ReturnsIntegerText()
    {
        AssertDigitsParse("en", ValueTypeKinds.Integer, "nine eight seven", "987");
    }

    [Theory]
    [InlineData("de")]
    [InlineData("en")]
    [InlineData("fr")]
    [InlineData("es")]
    [InlineData("it")]
    public void TryParseInput_WithDigitsPreferredMode_DateField_RawBlob_IsNotCommitted(string lang)
    {
        var parser = CreateParser(lang);

        // Eine ungetrennte Ziffernfolge ist hier kein gültiges Datum.
        // Der Test prüft nur Parserablehnung, keine nachfolgende Rückfrage.
        var result = parser.TryParseInput(
            false,
            ValueTypeKinds.Date,
            "08011980",
            [],
            [InputModes.Digits],
            out var value);

        Assert.False(result);
        Assert.Equal(string.Empty, value);
        Assert.NotEqual("08011980", value);
    }

    [Fact]
    public void TryParseInput_WithDigitsPreferredMode_DateField_DelimitedDate_ParsesViaDateParser()
    {
        var parser = CreateParser("de");

        var result = parser.TryParseInput(
            false,
            ValueTypeKinds.Date,
            "08.01.1980",
            [],
            [InputModes.Digits],
            out var value);

        Assert.True(result);
        Assert.Equal("1980-01-08", value);
    }

    [Fact]
    public void TryParseInput_WithDigitsPreferredMode_IntegerField_StillReturnsIntegerText()
    {
        AssertDigitsParse("de", ValueTypeKinds.Integer, "eins zwei drei", "123");
    }

    private static void AssertDigitsParse(
        string requestedIsoCode,
        string valueTypeKind,
        string transcript,
        string expected,
        bool codeStyle = false)
    {
        var parser = CreateParser(requestedIsoCode);

        var result = parser.TryParseInput(
            codeStyle,
            valueTypeKind,
            transcript,
            [],
            [InputModes.Digits],
            out var value);

        Assert.True(result);
        Assert.Equal(expected, value);
    }
}
