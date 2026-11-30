using System.Collections.Immutable;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormValueParserTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormValueParserTests))]
public sealed class FormValueParserMultiSelectTests
{
    [Fact]
    public void TryParseInput_MultiSelect_SingleSelection_ReturnsCode()
    {
        var options = ImmutableArray.Create(
            new FormChoiceOption("red", "Rot"),
            new FormChoiceOption("green", "Gr\u00fcn"),
            new FormChoiceOption("blue", "Blau"));

        var parser = CreateParser("de");

        var result = parser.TryParseInput(false, ValueTypeKinds.Set, "Rot", options, out var value);

        Assert.True(result);
        Assert.Equal("red", value);
    }

    [Fact]
    public void TryParseInput_MultiSelect_MultipleWithUnd_ReturnsPipeSeparated()
    {
        var options = ImmutableArray.Create(
            new FormChoiceOption("red", "rot"),
            new FormChoiceOption("green", "grun"),
            new FormChoiceOption("blue", "blau"));

        var parser = CreateParser("de");

        var result = parser.TryParseInput(false, ValueTypeKinds.Set, "rot und blau", options, out var value);

        Assert.True(result);
        Assert.Equal("blue|red", value);
    }

    [Fact]
    public void TryParseInput_MultiSelect_MultipleWithUnd_German_ReturnsPipeSeparated()
    {
        var options = ImmutableArray.Create(
            new FormChoiceOption("a", "Apfel"),
            new FormChoiceOption("b", "Birne"),
            new FormChoiceOption("c", "Kirsche"));

        var parser = CreateParser("de");

        var result = parser.TryParseInput(false, ValueTypeKinds.Set, "Apfel und Kirsche", options, out var value);

        Assert.True(result);
        Assert.Equal("a|c", value);
    }

    [Fact]
    public void TryParseInput_MultiSelect_MultipleWithAnd_ReturnsPipeSeparated()
    {
        var options = ImmutableArray.Create(
            new FormChoiceOption("a", "apple"),
            new FormChoiceOption("b", "banana"),
            new FormChoiceOption("c", "cherry"));

        var parser = CreateParser("en");

        var result = parser.TryParseInput(false, ValueTypeKinds.Set, "apple and cherry", options, out var value);

        Assert.True(result);
        Assert.Equal("a|c", value);
    }

    [Fact]
    public void TryParseInput_MultiSelect_DuplicatesRemoved()
    {
        var options = ImmutableArray.Create(
            new FormChoiceOption("a", "apfel"),
            new FormChoiceOption("b", "birne"));

        var parser = CreateParser("de");

        var result = parser.TryParseInput(false, ValueTypeKinds.Set, "apfel und apfel und birne", options, out var value);

        Assert.True(result);
        Assert.Equal("a|b", value);
    }

    [Fact]
    public void TryParseInput_MultiSelect_CommaList_CapturesRecognizedOptionOptimistically()
    {
        // Erkannte Optionen bleiben erhalten, auch wenn ein anderer Teil der
        // Kommaliste unbekannt ist. Eine spätere Bestätigung prüft dieser Test nicht.
        var options = ImmutableArray.Create(
            new FormChoiceOption("a", "Apfel"),
            new FormChoiceOption("b", "Birne"));

        var parser = CreateParser("de");

        var result = parser.TryParseInput(false, ValueTypeKinds.Set, "Apfel, Kirsche", options, out var value);

        Assert.True(result);
        Assert.Equal("a", value);
    }

    [Fact]
    public void TryParseInput_MultiSelect_CommaList_AllPartsUnrecognized_ReturnsFalse()
    {
        var options = ImmutableArray.Create(
            new FormChoiceOption("a", "Apfel"),
            new FormChoiceOption("b", "Birne"));

        var parser = CreateParser("de");

        var result = parser.TryParseInput(false, ValueTypeKinds.Set, "Kirsche, Pflaume", options, out _);

        Assert.False(result);
    }
}
