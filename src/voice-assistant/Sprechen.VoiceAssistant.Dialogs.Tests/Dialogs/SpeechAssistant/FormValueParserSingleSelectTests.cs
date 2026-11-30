using System.Collections.Immutable;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormValueParserTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormValueParserTests))]
public sealed class FormValueParserSingleSelectTests
{
    [Fact]
    public void TryParseInput_SingleSelect_ByDisplayName_ReturnsCode()
    {
        var options = ImmutableArray.Create(
            new FormChoiceOption("m", "M\u00e4nnlich"),
            new FormChoiceOption("f", "Weiblich"),
            new FormChoiceOption("d", "Divers"));

        var parser = CreateParser("de");

        var result = parser.TryParseInput(false, ValueTypeKinds.Enum, "M\u00e4nnlich", options, out var value);

        Assert.True(result);
        Assert.Equal("m", value);
    }

    [Fact]
    public void TryParseInput_SingleSelect_ByCode_ReturnsCode()
    {
        var options = ImmutableArray.Create(
            new FormChoiceOption("m", "M\u00e4nnlich"),
            new FormChoiceOption("f", "Weiblich"));

        var parser = CreateParser("de");

        var result = parser.TryParseInput(false, ValueTypeKinds.Enum, "f", options, out var value);

        Assert.True(result);
        Assert.Equal("f", value);
    }

    [Fact]
    public void TryParseInput_SingleSelect_ByNumber_ReturnsCode()
    {
        var options = ImmutableArray.Create(
            new FormChoiceOption("a", "Apfel"),
            new FormChoiceOption("b", "Birne"),
            new FormChoiceOption("c", "Kirsche"));

        var parser = CreateParser("de");

        var result = parser.TryParseInput(false, ValueTypeKinds.Enum, "2", options, out var value);

        Assert.True(result);
        Assert.Equal("b", value);
    }

    [Fact]
    public void TryParseInput_SingleSelect_CaseInsensitive()
    {
        var options = ImmutableArray.Create(
            new FormChoiceOption("yes", "Ja"),
            new FormChoiceOption("no", "Nein"));

        var parser = CreateParser("de");

        var result = parser.TryParseInput(false, ValueTypeKinds.Enum, "JA", options, out var value);

        Assert.True(result);
        Assert.Equal("yes", value);
    }

    [Fact]
    public void TryParseInput_SingleSelect_NoMatch_ReturnsFalse()
    {
        var options = ImmutableArray.Create(
            new FormChoiceOption("a", "Apfel"),
            new FormChoiceOption("b", "Birne"));

        var parser = CreateParser("de");

        var result = parser.TryParseInput(false, ValueTypeKinds.Enum, "Kirsche", options, out _);

        Assert.False(result);
    }

    [Fact]
    public void TryParseInput_SingleSelect_EmptyOptions_ReturnsFalse()
    {
        var parser = CreateParser("de");

        var result = parser.TryParseInput(false, ValueTypeKinds.Enum, "Apfel", [], out _);

        Assert.False(result);
    }

    [Fact]
    public void TryParseInput_SingleSelect_NumberOutOfRange_ReturnsFalse()
    {
        var options = ImmutableArray.Create(
            new FormChoiceOption("a", "Apfel"),
            new FormChoiceOption("b", "Birne"));

        var parser = CreateParser("de");

        var result = parser.TryParseInput(false, ValueTypeKinds.Enum, "5", options, out _);

        Assert.False(result);
    }
}
