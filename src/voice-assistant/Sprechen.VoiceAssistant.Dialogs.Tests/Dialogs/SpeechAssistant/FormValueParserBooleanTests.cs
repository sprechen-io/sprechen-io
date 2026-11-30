using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormValueParserTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormValueParserTests))]
public sealed class FormValueParserBooleanTests
{
    [Theory]
    [InlineData("ja", true)]
    [InlineData("Ja", true)]
    [InlineData("JA", true)]
    [InlineData("jawohl", true)]
    [InlineData("genau", true)]
    [InlineData("richtig", true)]
    [InlineData("stimmt", true)]
    [InlineData("nein", false)]
    [InlineData("Nein", false)]
    [InlineData("no", false)]
    [InlineData("falsch", false)]
    public void TryParseInput_YesNo_German_ParsesCorrectly(string input, bool expectedBool)
    {
        var parser = CreateParser("de");

        var result = parser.TryParseInput(false, ValueTypeKinds.Boolean, input, [], out var value);

        Assert.True(result);
        Assert.Equal(expectedBool ? "true" : "false", value);
    }

    [Theory]
    [InlineData("vielleicht")]
    [InlineData("eventuell")]
    [InlineData("")]
    [InlineData("   ")]
    public void TryParseInput_YesNo_German_InvalidInput_ReturnsFalse(string input)
    {
        var parser = CreateParser("de");

        var result = parser.TryParseInput(false, ValueTypeKinds.Boolean, input, [], out _);

        Assert.False(result);
    }

    [Theory]
    [InlineData("yes", true)]
    [InlineData("Yes", true)]
    [InlineData("yeah", true)]
    [InlineData("yep", true)]
    [InlineData("correct", true)]
    [InlineData("right", true)]
    [InlineData("no", false)]
    [InlineData("No", false)]
    [InlineData("nope", false)]
    [InlineData("wrong", false)]
    public void TryParseInput_YesNo_English_ParsesCorrectly(string input, bool expectedBool)
    {
        var parser = CreateParser("en");

        var result = parser.TryParseInput(false, ValueTypeKinds.Boolean, input, [], out var value);

        Assert.True(result);
        Assert.Equal(expectedBool ? "true" : "false", value);
    }

    [Theory]
    [InlineData("oui", true)]
    [InlineData("daccord", true)]  // Normalisierte Schreibweise ohne Apostroph.
    [InlineData("non", false)]
    public void TryParseInput_YesNo_French_ParsesCorrectly(string input, bool expectedBool)
    {
        var parser = CreateParser("fr");

        var result = parser.TryParseInput(false, ValueTypeKinds.Boolean, input, [], out var value);

        Assert.True(result);
        Assert.Equal(expectedBool ? "true" : "false", value);
    }

    [Fact]
    public void TryParseInput_CodeStyleOnBooleanValueType_StillParsesBoolean()
    {
        var parser = CreateParser("de");

        var result = parser.TryParseInput(true, ValueTypeKinds.Boolean, "ja", [], out var value);

        Assert.True(result);
        Assert.Equal("true", value);
    }
}
