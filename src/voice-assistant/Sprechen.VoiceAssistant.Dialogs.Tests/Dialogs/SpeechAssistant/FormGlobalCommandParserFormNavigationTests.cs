using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormGlobalCommandParserTestContract;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormGlobalCommandParserTests))]
public sealed class FormGlobalCommandParserFormNavigationTests
{
    [Fact]
    public void TryParse_WhenFallbackContainsOpenApplicationsCommand_ParsesOpenApplications()
    {
        var parsed = new FormalCommandInput("anwendungskatalog \u00f6ffnen")
            .TryParse(out var commandId, out var argument);

        Assert.True(parsed);
        Assert.Equal(GlobalCommandIds.OpenApplications, commandId);
        Assert.Null(argument);
    }

    [Theory]
    [InlineData("anwendungskatalog \u00f6ffnen")]
    [InlineData("anwendungen \u00f6ffnen")]
    public void TryParse_WhenOpenApplicationsUtteranceSpoken_ParsesOpenApplications(string transcript)
    {
        var parsed = new FormalCommandInput(transcript)
            .TryParse(out var commandId, out var argument);

        Assert.True(parsed);
        Assert.Equal(GlobalCommandIds.OpenApplications, commandId);
        Assert.Null(argument);
    }

    [Fact]
    public void TryParse_WhenFallbackCommandRequiresArgument_ExtractsArgument()
    {
        var parsed = new FormalCommandInput("wechsle zu teil 2")
            .TryParse(out var commandId, out var argument);

        Assert.True(parsed);
        Assert.Equal(GlobalCommandIds.SwitchForm, commandId);
        Assert.Equal("teil 2", argument);
    }

    [Fact]
    public void TryParse_WhenArgumentContainsTrailingPoliteNoise_TrimsArgument()
    {
        var parsed = new FormalCommandInput("wechsle zu teil 2 bitte")
            .TryParse(out var commandId, out var argument);

        Assert.True(parsed);
        Assert.Equal(GlobalCommandIds.SwitchForm, commandId);
        Assert.Equal("teil 2", argument);
    }

    [Fact]
    public void TryParse_WhenArgumentContainsOnlyPoliteNoise_ReturnsFalse()
    {
        var parsed = new FormalCommandInput("wechsle zu bitte")
            .TryParse(out var commandId, out var argument);

        Assert.False(parsed);
        Assert.Equal(string.Empty, commandId);
        Assert.Null(argument);
    }

    [Fact]
    public void TryParse_GeheZuFormularWithArgument_ResolvesSwitchForm()
    {
        var parsed = new FormalCommandInput("gehe zu formular kontakt")
            .TryParse(out var commandId, out var argument);

        Assert.True(parsed);
        Assert.Equal(GlobalCommandIds.SwitchForm, commandId);
        Assert.Equal("kontakt", argument);
    }

    [Fact]
    public void TryParse_GeheZuFormularExact_ResolvesSwitchForm()
    {
        var parsed = new FormalCommandInput("gehe zu formular")
            .TryParse(out var commandId, out var argument);

        Assert.True(parsed);
        Assert.Equal(GlobalCommandIds.SwitchForm, commandId);
        Assert.Null(argument);
    }

    [Fact]
    public void TryParse_WechsleZuWithArgument_ResolvesSwitchForm()
    {
        var parsed = new FormalCommandInput("wechsle zu kontakt")
            .TryParse(out var commandId, out var argument);

        Assert.True(parsed);
        Assert.Equal(GlobalCommandIds.SwitchForm, commandId);
        Assert.Equal("kontakt", argument);
    }
}
