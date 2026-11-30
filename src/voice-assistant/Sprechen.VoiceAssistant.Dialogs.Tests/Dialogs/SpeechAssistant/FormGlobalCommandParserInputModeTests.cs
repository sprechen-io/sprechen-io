using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormGlobalCommandParserTestContract;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormGlobalCommandParserTests))]
public sealed class FormGlobalCommandParserInputModeTests
{
    [Fact]
    public void TryParse_WhenFallbackContainsInputModeCommand_ParsesSpellingMode()
    {
        var parsed = new FormalCommandInput("buchstabieren")
            .TryParse(out var commandId, out var argument);

        Assert.True(parsed);
        Assert.Equal(GlobalCommandIds.InputModeSpelling, commandId);
        Assert.Null(argument);
    }

    [Fact]
    public void TryParse_WhenFallbackContainsKeyboardModeCommand_ParsesKeyboardMode()
    {
        var parsed = new FormalCommandInput("tastatureingabe")
            .TryParse(out var commandId, out var argument);

        Assert.True(parsed);
        Assert.Equal(GlobalCommandIds.InputModeKeyboard, commandId);
        Assert.Null(argument);
    }

    [Fact]
    public void TryParse_WhenFallbackContainsDigitsModeCommand_ParsesDigitsMode()
    {
        var parsed = new FormalCommandInput("ziffernmodus")
            .TryParse(out var commandId, out var argument);

        Assert.True(parsed);
        Assert.Equal(GlobalCommandIds.InputModeDigits, commandId);
        Assert.Null(argument);
    }

    [Fact]
    public void TryParse_WhenFallbackContainsLiteralModeCommand_ParsesLiteralMode()
    {
        var parsed = new FormalCommandInput("w\u00f6rtlich")
            .TryParse(out var commandId, out var argument);

        Assert.True(parsed);
        Assert.Equal(GlobalCommandIds.InputModeLiteral, commandId);
        Assert.Null(argument);
    }

    [Fact]
    public void TryParse_WhenFallbackContainsLiteralOffCommand_ParsesLiteralOffMode()
    {
        var parsed = new FormalCommandInput("w\u00f6rtlich aus")
            .TryParse(out var commandId, out var argument);

        Assert.True(parsed);
        Assert.Equal(GlobalCommandIds.InputModeLiteralOff, commandId);
        Assert.Null(argument);
    }
}
