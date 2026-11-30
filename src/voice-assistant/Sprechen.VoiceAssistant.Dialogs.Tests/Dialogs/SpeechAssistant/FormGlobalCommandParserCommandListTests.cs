using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormGlobalCommandParserTestContract;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormGlobalCommandParserTests))]
public sealed class FormGlobalCommandParserCommandListTests
{
    [Fact]
    public void TryParse_WhenFallbackContainsFieldGroupListCommand_ParsesFieldGroupListCommand()
    {
        var parsed = new FormalCommandInput("welche feldgruppen")
            .TryParse(out var commandId, out var argument);

        Assert.True(parsed);
        Assert.Equal(GlobalCommandIds.FieldGroupList, commandId);
        Assert.Null(argument);
    }

    [Fact]
    public void TryParse_WhenFallbackContainsFieldListCommand_ParsesFieldListCommand()
    {
        var parsed = new FormalCommandInput("welche felder")
            .TryParse(out var commandId, out var argument);

        Assert.True(parsed);
        Assert.Equal(GlobalCommandIds.FieldList, commandId);
        Assert.Null(argument);
    }

    [Theory]
    [InlineData("welche befehle")]
    [InlineData("was kann ich sagen")]
    public void TryParse_WhenFallbackContainsCommandListUtterance_ParsesCommandListCommand(string transcript)
    {
        var parsed = new FormalCommandInput(transcript)
            .TryParse(out var commandId, out var argument);

        Assert.True(parsed);
        Assert.Equal(GlobalCommandIds.CommandList, commandId);
        Assert.Null(argument);
    }

    [Fact]
    public void TryParse_WhenFieldListUtteranceUsed_DoesNotShadowToCommandList()
    {
        var parsed = new FormalCommandInput("welche felder")
            .TryParse(out var commandId, out _);

        Assert.True(parsed);
        Assert.Equal(GlobalCommandIds.FieldList, commandId);
    }
}
