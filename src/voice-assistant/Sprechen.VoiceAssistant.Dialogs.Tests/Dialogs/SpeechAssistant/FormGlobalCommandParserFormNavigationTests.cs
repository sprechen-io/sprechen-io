using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormGlobalCommandParserTestContract;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormGlobalCommandParserTests))]
public sealed class FormGlobalCommandParserFormNavigationTests
{
    [Fact]
    public void TryParse_WhenFallbackContainsOpenApplicationsCommand_ParsesOpenApplications()
    {
        var contract = CreateContract();

        var parsed = FormGlobalCommandParser.TryParse(
            contract,
            transcript: "anwendungskatalog \u00f6ffnen",
            isoCode: "de",
            politenessLevel: PolitenessLevel.Formal,
            out var commandId,
            out var argument);

        Assert.True(parsed);
        Assert.Equal(GlobalCommandIds.OpenApplications, commandId);
        Assert.Null(argument);
    }

    [Theory]
    [InlineData("anwendungskatalog \u00f6ffnen")]
    [InlineData("anwendungen \u00f6ffnen")]
    public void TryParse_WhenOpenApplicationsUtteranceSpoken_ParsesOpenApplications(string transcript)
    {
        var contract = CreateContract();

        var parsed = FormGlobalCommandParser.TryParse(
            contract,
            transcript,
            isoCode: "de",
            politenessLevel: PolitenessLevel.Formal,
            out var commandId,
            out var argument);

        Assert.True(parsed);
        Assert.Equal(GlobalCommandIds.OpenApplications, commandId);
        Assert.Null(argument);
    }

    [Fact]
    public void TryParse_WhenFallbackCommandRequiresArgument_ExtractsArgument()
    {
        var contract = CreateContract();

        var parsed = FormGlobalCommandParser.TryParse(
            contract,
            transcript: "wechsle zu teil 2",
            isoCode: "de",
            politenessLevel: PolitenessLevel.Formal,
            out var commandId,
            out var argument);

        Assert.True(parsed);
        Assert.Equal(GlobalCommandIds.SwitchForm, commandId);
        Assert.Equal("teil 2", argument);
    }

    [Fact]
    public void TryParse_WhenArgumentContainsTrailingPoliteNoise_TrimsArgument()
    {
        var contract = CreateContract();

        var parsed = FormGlobalCommandParser.TryParse(
            contract,
            transcript: "wechsle zu teil 2 bitte",
            isoCode: "de",
            politenessLevel: PolitenessLevel.Formal,
            out var commandId,
            out var argument);

        Assert.True(parsed);
        Assert.Equal(GlobalCommandIds.SwitchForm, commandId);
        Assert.Equal("teil 2", argument);
    }

    [Fact]
    public void TryParse_WhenArgumentContainsOnlyPoliteNoise_ReturnsFalse()
    {
        var contract = CreateContract();

        var parsed = FormGlobalCommandParser.TryParse(
            contract,
            transcript: "wechsle zu bitte",
            isoCode: "de",
            politenessLevel: PolitenessLevel.Formal,
            out var commandId,
            out var argument);

        Assert.False(parsed);
        Assert.Equal(string.Empty, commandId);
        Assert.Null(argument);
    }

    [Fact]
    public void TryParse_GeheZuFormularWithArgument_ResolvesSwitchForm()
    {
        var contract = CreateContract();

        var parsed = FormGlobalCommandParser.TryParse(
            contract,
            transcript: "gehe zu formular kontakt",
            isoCode: "de",
            politenessLevel: PolitenessLevel.Formal,
            out var commandId,
            out var argument);

        Assert.True(parsed);
        Assert.Equal(GlobalCommandIds.SwitchForm, commandId);
        Assert.Equal("kontakt", argument);
    }

    [Fact]
    public void TryParse_GeheZuFormularExact_ResolvesSwitchForm()
    {
        var contract = CreateContract();

        var parsed = FormGlobalCommandParser.TryParse(
            contract,
            transcript: "gehe zu formular",
            isoCode: "de",
            politenessLevel: PolitenessLevel.Formal,
            out var commandId,
            out var argument);

        Assert.True(parsed);
        Assert.Equal(GlobalCommandIds.SwitchForm, commandId);
        Assert.Null(argument);
    }

    [Fact]
    public void TryParse_WechsleZuWithArgument_ResolvesSwitchForm()
    {
        var contract = CreateContract();

        var parsed = FormGlobalCommandParser.TryParse(
            contract,
            transcript: "wechsle zu kontakt",
            isoCode: "de",
            politenessLevel: PolitenessLevel.Formal,
            out var commandId,
            out var argument);

        Assert.True(parsed);
        Assert.Equal(GlobalCommandIds.SwitchForm, commandId);
        Assert.Equal("kontakt", argument);
    }
}
