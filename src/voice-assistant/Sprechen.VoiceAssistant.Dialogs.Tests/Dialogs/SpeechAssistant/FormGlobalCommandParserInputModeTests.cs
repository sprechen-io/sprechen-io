using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormGlobalCommandParserTestContract;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormGlobalCommandParserTests))]
public sealed class FormGlobalCommandParserInputModeTests
{
    [Fact]
    public void TryParse_WhenFallbackContainsInputModeCommand_ParsesSpellingMode()
    {
        var contract = CreateContract();

        var parsed = FormGlobalCommandParser.TryParse(
            contract,
            transcript: "buchstabieren",
            isoCode: "de",
            politenessLevel: PolitenessLevel.Formal,
            out var commandId,
            out var argument);

        Assert.True(parsed);
        Assert.Equal(GlobalCommandIds.InputModeSpelling, commandId);
        Assert.Null(argument);
    }

    [Fact]
    public void TryParse_WhenFallbackContainsKeyboardModeCommand_ParsesKeyboardMode()
    {
        var contract = CreateContract();

        var parsed = FormGlobalCommandParser.TryParse(
            contract,
            transcript: "tastatureingabe",
            isoCode: "de",
            politenessLevel: PolitenessLevel.Formal,
            out var commandId,
            out var argument);

        Assert.True(parsed);
        Assert.Equal(GlobalCommandIds.InputModeKeyboard, commandId);
        Assert.Null(argument);
    }

    [Fact]
    public void TryParse_WhenFallbackContainsDigitsModeCommand_ParsesDigitsMode()
    {
        var contract = CreateContract();

        var parsed = FormGlobalCommandParser.TryParse(
            contract,
            transcript: "ziffernmodus",
            isoCode: "de",
            politenessLevel: PolitenessLevel.Formal,
            out var commandId,
            out var argument);

        Assert.True(parsed);
        Assert.Equal(GlobalCommandIds.InputModeDigits, commandId);
        Assert.Null(argument);
    }

    [Fact]
    public void TryParse_WhenFallbackContainsLiteralModeCommand_ParsesLiteralMode()
    {
        var contract = CreateContract();

        var parsed = FormGlobalCommandParser.TryParse(
            contract,
            transcript: "w\u00f6rtlich",
            isoCode: "de",
            politenessLevel: PolitenessLevel.Formal,
            out var commandId,
            out var argument);

        Assert.True(parsed);
        Assert.Equal(GlobalCommandIds.InputModeLiteral, commandId);
        Assert.Null(argument);
    }

    [Fact]
    public void TryParse_WhenFallbackContainsLiteralOffCommand_ParsesLiteralOffMode()
    {
        var contract = CreateContract();

        var parsed = FormGlobalCommandParser.TryParse(
            contract,
            transcript: "w\u00f6rtlich aus",
            isoCode: "de",
            politenessLevel: PolitenessLevel.Formal,
            out var commandId,
            out var argument);

        Assert.True(parsed);
        Assert.Equal(GlobalCommandIds.InputModeLiteralOff, commandId);
        Assert.Null(argument);
    }
}
