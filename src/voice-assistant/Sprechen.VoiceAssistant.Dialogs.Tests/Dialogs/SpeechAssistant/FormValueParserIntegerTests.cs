using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormValueParserTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormValueParserTests))]
public sealed class FormValueParserIntegerTests
{
    [Theory]
    [InlineData("42", 42)]
    [InlineData("  42  ", 42)]
    [InlineData("-5", -5)]
    [InlineData("0", 0)]
    [InlineData("123456", 123456)]
    [InlineData("ich sage 7", 7)]
    [InlineData("nummer 99", 99)]
    public void TryParseInput_Number_ParsesCorrectly(string input, int expected)
    {
        var parser = CreateParser("de");

        var result = parser.TryParseInput(false, ValueTypeKinds.Integer, input, [], out var value);

        Assert.True(result);
        Assert.Equal(expected.ToString(), value);
    }

    [Theory]
    [InlineData("en", "One", 1)]
    [InlineData("en", "party size two", 2)]
    [InlineData("de", "Personen eins", 1)]
    public void TryParseInput_Number_ParsesSpokenNumberWords(string isoCode, string input, int expected)
    {
        var parser = CreateParser(isoCode);

        var result = parser.TryParseInput(false, ValueTypeKinds.Integer, input, [], out var value);

        Assert.True(result);
        Assert.Equal(expected.ToString(), value);
    }

    [Theory]
    [InlineData("en", "nine eight seven")]
    [InlineData("de", "neun acht sieben")]
    public void TryParseInput_Number_RejectsDigitSequencesOutsideDigitsMode(string isoCode, string input)
    {
        var parser = CreateParser(isoCode);

        var result = parser.TryParseInput(false, ValueTypeKinds.Integer, input, [], out var value);

        Assert.False(result);
        Assert.Equal(string.Empty, value);
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("keine Zahl")]
    public void TryParseInput_Number_InvalidInput_ReturnsFalse(string input)
    {
        var parser = CreateParser("de");

        var result = parser.TryParseInput(false, ValueTypeKinds.Integer, input, [], out _);

        Assert.False(result);
    }
}
