using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormValueParserTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormValueParserTests))]
public sealed class FormValueParserSingleSelectTests
{
    [Fact]
    public void TryParseInput_SingleSelect_ByDisplayName_ReturnsCode()
    {
        var result = TryParseSelection("de", ValueTypeKinds.Enum, "M\u00e4nnlich",
        [
            new("m", "M\u00e4nnlich"),
            new("f", "Weiblich"),
            new("d", "Divers")
        ], out var value);

        Assert.True(result);
        Assert.Equal("m", value);
    }

    [Fact]
    public void TryParseInput_SingleSelect_ByCode_ReturnsCode()
    {
        var result = TryParseSelection("de", ValueTypeKinds.Enum, "f",
        [
            new("m", "M\u00e4nnlich"),
            new("f", "Weiblich")
        ], out var value);

        Assert.True(result);
        Assert.Equal("f", value);
    }

    [Fact]
    public void TryParseInput_SingleSelect_ByNumber_ReturnsCode()
    {
        var result = TryParseSelection("de", ValueTypeKinds.Enum, "2",
            CreateAppleAndPearOptions().Add(new("c", "Kirsche")), out var value);

        Assert.True(result);
        Assert.Equal("b", value);
    }

    [Fact]
    public void TryParseInput_SingleSelect_CaseInsensitive()
    {
        var result = TryParseSelection("de", ValueTypeKinds.Enum, "JA",
        [
            new("yes", "Ja"),
            new("no", "Nein")
        ], out var value);

        Assert.True(result);
        Assert.Equal("yes", value);
    }

    [Fact]
    public void TryParseInput_SingleSelect_NoMatch_ReturnsFalse()
    {
        var result = TryParseSelection("de", ValueTypeKinds.Enum, "Kirsche",
            CreateAppleAndPearOptions(), out _);

        Assert.False(result);
    }

    [Fact]
    public void TryParseInput_SingleSelect_EmptyOptions_ReturnsFalse()
    {
        var result = TryParseSelection("de", ValueTypeKinds.Enum, "Apfel", [], out _);

        Assert.False(result);
    }

    [Fact]
    public void TryParseInput_SingleSelect_NumberOutOfRange_ReturnsFalse()
    {
        var result = TryParseSelection("de", ValueTypeKinds.Enum, "5",
            CreateAppleAndPearOptions(), out _);

        Assert.False(result);
    }
}
