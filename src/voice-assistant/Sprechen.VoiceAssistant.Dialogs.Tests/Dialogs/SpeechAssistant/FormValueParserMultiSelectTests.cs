using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormValueParserTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormValueParserTests))]
public sealed class FormValueParserMultiSelectTests
{
    [Fact]
    public void TryParseInput_MultiSelect_SingleSelection_ReturnsCode()
    {
        var result = TryParseSelection("de", ValueTypeKinds.Set, "Rot",
        [
            new("red", "Rot"),
            new("green", "Gr\u00fcn"),
            new("blue", "Blau")
        ], out var value);

        Assert.True(result);
        Assert.Equal("red", value);
    }

    [Fact]
    public void TryParseInput_MultiSelect_MultipleWithUnd_ReturnsPipeSeparated()
    {
        var result = TryParseSelection("de", ValueTypeKinds.Set, "rot und blau",
        [
            new("red", "rot"),
            new("green", "grun"),
            new("blue", "blau")
        ], out var value);

        Assert.True(result);
        Assert.Equal("blue|red", value);
    }

    [Fact]
    public void TryParseInput_MultiSelect_MultipleWithUnd_German_ReturnsPipeSeparated()
    {
        var result = TryParseSelection("de", ValueTypeKinds.Set, "Apfel und Kirsche",
            CreateAppleAndPearOptions().Add(new("c", "Kirsche")), out var value);

        Assert.True(result);
        Assert.Equal("a|c", value);
    }

    [Fact]
    public void TryParseInput_MultiSelect_MultipleWithAnd_ReturnsPipeSeparated()
    {
        var result = TryParseSelection("en", ValueTypeKinds.Set, "apple and cherry",
        [
            new("a", "apple"),
            new("b", "banana"),
            new("c", "cherry")
        ], out var value);

        Assert.True(result);
        Assert.Equal("a|c", value);
    }

    [Fact]
    public void TryParseInput_MultiSelect_DuplicatesRemoved()
    {
        var result = TryParseSelection("de", ValueTypeKinds.Set, "apfel und apfel und birne",
        [
            new("a", "apfel"),
            new("b", "birne")
        ], out var value);

        Assert.True(result);
        Assert.Equal("a|b", value);
    }

    [Fact]
    public void TryParseInput_MultiSelect_CommaList_CapturesRecognizedOptionOptimistically()
    {
        // Erkannte Optionen bleiben erhalten, auch wenn ein anderer Teil der
        // Kommaliste unbekannt ist. Eine spätere Bestätigung prüft dieser Test nicht.
        var result = TryParseSelection("de", ValueTypeKinds.Set, "Apfel, Kirsche",
            CreateAppleAndPearOptions(), out var value);

        Assert.True(result);
        Assert.Equal("a", value);
    }

    [Fact]
    public void TryParseInput_MultiSelect_CommaList_AllPartsUnrecognized_ReturnsFalse()
    {
        var result = TryParseSelection("de", ValueTypeKinds.Set, "Kirsche, Pflaume",
            CreateAppleAndPearOptions(), out _);

        Assert.False(result);
    }
}
