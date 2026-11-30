using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormGlobalCommandParserTestContract;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormGlobalCommandParserTests))]
public sealed class FormGlobalCommandParserFieldNavigationTests
{
    [Fact]
    public void TryParse_GeheZuWithArgument_ResolvesJumpTo()
    {
        var contract = CreateContract();

        var parsed = FormGlobalCommandParser.TryParse(
            contract,
            transcript: "gehe zu nachname",
            isoCode: "de",
            politenessLevel: PolitenessLevel.Formal,
            out var commandId,
            out var argument);

        Assert.True(parsed);
        Assert.Equal(GlobalCommandIds.JumpTo, commandId);
        Assert.Equal("nachname", argument);
    }

    [Fact]
    public void TryParse_GeheZurWithArgument_ResolvesJumpTo()
    {
        var contract = CreateContract();

        var parsed = FormGlobalCommandParser.TryParse(
            contract,
            transcript: "gehe zur bonusfrage",
            isoCode: "de",
            politenessLevel: PolitenessLevel.Formal,
            out var commandId,
            out var argument);

        Assert.True(parsed);
        Assert.Equal(GlobalCommandIds.JumpTo, commandId);
        Assert.Equal("bonusfrage", argument);
    }

    [Fact]
    public void TryParse_GeheZumWithArgument_ResolvesJumpTo()
    {
        var contract = CreateContract();

        var parsed = FormGlobalCommandParser.TryParse(
            contract,
            transcript: "gehe zum hauptpreis",
            isoCode: "de",
            politenessLevel: PolitenessLevel.Formal,
            out var commandId,
            out var argument);

        Assert.True(parsed);
        Assert.Equal(GlobalCommandIds.JumpTo, commandId);
        Assert.Equal("hauptpreis", argument);
    }

    [Fact]
    public void TryParse_SpringeZuWithArgument_ResolvesJumpTo()
    {
        var contract = CreateContract();

        var parsed = FormGlobalCommandParser.TryParse(
            contract,
            transcript: "springe zu nachname",
            isoCode: "de",
            politenessLevel: PolitenessLevel.Formal,
            out var commandId,
            out var argument);

        Assert.True(parsed);
        Assert.Equal(GlobalCommandIds.JumpTo, commandId);
        Assert.Equal("nachname", argument);
    }

    [Theory]
    [InlineData("nachstes offenes pflichtfeld")]
    [InlineData("zum nachsten auszufullenden feld")]
    public void TryParse_NextOpenRequiredFieldUtterance_ResolvesToNextOpenRequiredField(string transcript)
    {
        var contract = CreateContract();

        var parsed = FormGlobalCommandParser.TryParse(
            contract,
            transcript,
            isoCode: "de",
            politenessLevel: PolitenessLevel.Formal,
            out var commandId,
            out _);

        Assert.True(parsed);
        Assert.Equal(GlobalCommandIds.NextOpenRequiredField, commandId);
    }

    [Theory]
    [InlineData("weiter")]
    [InlineData("nächstes feld")]
    public void TryParse_PlainNextUtterance_StillResolvesToNext_NotShadowedByOpenRequired(string transcript)
    {
        var contract = CreateContract();

        var parsed = FormGlobalCommandParser.TryParse(
            contract,
            transcript,
            isoCode: "de",
            politenessLevel: PolitenessLevel.Formal,
            out var commandId,
            out _);

        Assert.True(parsed);
        Assert.Equal(GlobalCommandIds.Next, commandId);
    }
}
