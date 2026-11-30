using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormChoiceParserTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormValueParserTests))]
public sealed class FormValueParserSingleSelectTests
{
    [Fact]
    public void TryParseInput_SingleSelect_ByDisplayName_ReturnsCode()
    {
        AssertSelectionValue("de", ValueTypeKinds.Enum, "M\u00e4nnlich",
            CreateBinaryGenderOptions().Add(new("d", "Divers")), "m");
    }

    [Fact]
    public void TryParseInput_SingleSelect_ByCode_ReturnsCode()
    {
        AssertSelectionValue("de", ValueTypeKinds.Enum, "f",
            CreateBinaryGenderOptions(), "f");
    }

    [Fact]
    public void TryParseInput_SingleSelect_ByNumber_ReturnsCode()
    {
        AssertSelectionValue("de", ValueTypeKinds.Enum, "2",
            CreateApplePearAndCherryOptions(), "b");
    }

    [Fact]
    public void TryParseInput_SingleSelect_CaseInsensitive()
    {
        AssertSelectionValue("de", ValueTypeKinds.Enum, "JA",
            [
                new("yes", "Ja"),
                new("no", "Nein")
            ], "yes");
    }

    [Fact]
    public void TryParseInput_SingleSelect_NoMatch_ReturnsFalse()
    {
        AssertSelectionRejected("de", ValueTypeKinds.Enum, "Kirsche",
            CreateAppleAndPearOptions());
    }

    [Fact]
    public void TryParseInput_SingleSelect_EmptyOptions_ReturnsFalse()
    {
        AssertSelectionRejected("de", ValueTypeKinds.Enum, "Apfel", []);
    }

    [Fact]
    public void TryParseInput_SingleSelect_NumberOutOfRange_ReturnsFalse()
    {
        AssertSelectionRejected("de", ValueTypeKinds.Enum, "5",
            CreateAppleAndPearOptions());
    }
}
