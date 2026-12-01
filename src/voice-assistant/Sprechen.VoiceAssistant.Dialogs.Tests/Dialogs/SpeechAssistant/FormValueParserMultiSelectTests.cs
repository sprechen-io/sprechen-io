using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormChoiceParserTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormValueParserTests))]
public sealed class FormValueParserMultiSelectTests
{
    [Fact]
    public void TryParseInput_MultiSelect_SingleSelection_ReturnsCode()
    {
        AssertSelectionValue("de", ValueTypeKinds.Set, "Rot",
            CreateColorOptions("Rot", "Gr\u00fcn", "Blau"), "red");
    }

    [Fact]
    public void TryParseInput_MultiSelect_MultipleWithUnd_ReturnsPipeSeparated()
    {
        AssertSelectionValue("de", ValueTypeKinds.Set, "rot und blau",
            CreateColorOptions("rot", "grun", "blau"), "blue|red");
    }

    [Fact]
    public void TryParseInput_MultiSelect_MultipleWithUnd_German_ReturnsPipeSeparated()
    {
        AssertSelectionValue("de", ValueTypeKinds.Set, "Apfel und Kirsche",
            CreateApplePearAndCherryOptions(), "a|c");
    }

    [Fact]
    public void TryParseInput_MultiSelect_MultipleWithAnd_ReturnsPipeSeparated()
    {
        AssertSelectionValue("en", ValueTypeKinds.Set, "apple and cherry",
            [
                new("a", "apple"),
                new("b", "banana"),
                new("c", "cherry")
            ], "a|c");
    }

    [Fact]
    public void TryParseInput_MultiSelect_DuplicatesRemoved()
    {
        AssertSelectionValue("de", ValueTypeKinds.Set, "apfel und apfel und birne",
            CreateAppleAndPearOptions("apfel", "birne"), "a|b");
    }

    [Fact]
    public void TryParseInput_MultiSelect_CommaList_CapturesRecognizedOptionOptimistically()
    {
        // Erkannte Optionen bleiben erhalten, auch wenn ein anderer Teil der
        // Kommaliste unbekannt ist. Eine spätere Bestätigung prüft dieser Test nicht.
        AssertSelectionValue("de", ValueTypeKinds.Set, "Apfel, Kirsche",
            CreateAppleAndPearOptions(), "a");
    }

    [Fact]
    public void TryParseInput_MultiSelect_CommaList_AllPartsUnrecognized_ReturnsFalse()
    {
        AssertSelectionRejected("de", ValueTypeKinds.Set, "Kirsche, Pflaume",
            CreateAppleAndPearOptions());
    }
}
