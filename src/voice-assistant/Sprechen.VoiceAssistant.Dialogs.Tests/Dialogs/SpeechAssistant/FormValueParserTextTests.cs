using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormValueParserTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormValueParserTests))]
public sealed class FormValueParserTextTests
{
    [Theory]
    [InlineData("de", "Hallo Welt", "Hallo Welt")]
    [InlineData("en", "Hello World", "Hello World")]
    [InlineData("de", "  trimmed  ", "trimmed")]
    [InlineData("de", "123", "123")]
    [InlineData("de", "Müller", "Müller")]
    public void TryParseInput_Text_ReturnsTrimmmedText(string lang, string input, string expected)
    {
        var parser = CreateParser(lang);

        var result = parser.TryParseInput(false, ValueTypeKinds.String, input, [], out var value);

        Assert.True(result);
        Assert.Equal(expected, value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t\n")]
    public void TryParseInput_Text_EmptyString_ReturnsFalse(string input)
    {
        var parser = CreateParser("de");

        var result = parser.TryParseInput(false, ValueTypeKinds.String, input, [], out var value);

        Assert.False(result);
        Assert.Equal(string.Empty, value);
    }

    [Theory]
    [InlineData("ABC123", "ABC123")]
    [InlineData("abc 123", "abc123")]
    [InlineData("A-B-C", "ABC")]
    [InlineData("  code  ", "code")]
    [InlineData("12-34-56", "123456")]
    public void TryParseInput_Code_NormalizesCorrectly(string input, string expected)
    {
        var parser = CreateParser("de");

        var result = parser.TryParseInput(true, ValueTypeKinds.String, input, [], out var value);

        Assert.True(result);
        Assert.Equal(expected, value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("---")]
    public void TryParseInput_Code_EmptyResult_ReturnsFalse(string input)
    {
        var parser = CreateParser("de");

        var result = parser.TryParseInput(true, ValueTypeKinds.String, input, [], out _);

        Assert.False(result);
    }

    [Fact]
    public void TryParseInput_WithLiteralPreferredMode_PreservesTranscript()
    {
        var parser = CreateParser("de");

        var result = parser.TryParseInput(
            true,
            ValueTypeKinds.String,
            "A-B 12",
            [],
            [InputModes.Literal],
            out var value);

        Assert.True(result);
        Assert.Equal("A-B 12", value);
    }

    [Fact]
    public void TryParseInput_NullValueTypeKind_DefaultsToText()
    {
        var parser = CreateParser("de");

        var result = parser.TryParseInput(false, null!, "hello", [], out var value);

        Assert.True(result);
        Assert.Equal("hello", value);
    }

    [Fact]
    public void TryParseInput_EmptyValueTypeKind_DefaultsToText()
    {
        var parser = CreateParser("de");

        var result = parser.TryParseInput(false, "", "hello", [], out var value);

        Assert.True(result);
        Assert.Equal("hello", value);
    }

    [Fact]
    public void TryParseInput_UnknownValueTypeKind_FallsBackToTrimmedText()
    {
        var parser = CreateParser("de");

        var result = parser.TryParseInput(false, "unknownKind", "  hello  ", [], out var value);

        Assert.True(result);
        Assert.Equal("hello", value);
    }
}
