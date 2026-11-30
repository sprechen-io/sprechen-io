using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormValueParserTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormValueParserTests))]
public sealed class FormValueParserDateAndTimeTests
{
    [Theory]
    [InlineData("de", "2025-01-25", "2025-01-25")]
    [InlineData("de", "25.01.2025", "2025-01-25")]
    [InlineData("de", "25. Januar 2025", "2025-01-25")]
    [InlineData("en", "2025-01-25", "2025-01-25")]
    [InlineData("en", "January 25, 2025", "2025-01-25")]
    [InlineData("en", "01/25/2025", "2025-01-25")]
    public void TryParseInput_Date_ParsesCorrectly(string lang, string input, string expected)
    {
        var parser = CreateParser(lang);

        var result = parser.TryParseInput(false, ValueTypeKinds.Date, input, [], out var value);

        Assert.True(result);
        Assert.Equal(expected, value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("not a date")]
    [InlineData("32.13.2025")]
    public void TryParseInput_Date_InvalidInput_ReturnsFalse(string input)
    {
        var parser = CreateParser("de");

        var result = parser.TryParseInput(false, ValueTypeKinds.Date, input, [], out _);

        Assert.False(result);
    }

    [Theory]
    [InlineData("de", "14:30", "14:30")]
    [InlineData("de", "14:30:00", "14:30")]
    [InlineData("de", "9:05", "09:05")]
    [InlineData("en", "2:30 PM", "14:30")]
    [InlineData("en", "14:30", "14:30")]
    public void TryParseInput_Time_ParsesCorrectly(string lang, string input, string expected)
    {
        var parser = CreateParser(lang);

        var result = parser.TryParseInput(false, ValueTypeKinds.Time, input, [], out var value);

        Assert.True(result);
        Assert.Equal(expected, value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("not a time")]
    [InlineData("25:00")]
    public void TryParseInput_Time_InvalidInput_ReturnsFalse(string input)
    {
        var parser = CreateParser("de");

        var result = parser.TryParseInput(false, ValueTypeKinds.Time, input, [], out _);

        Assert.False(result);
    }
}
