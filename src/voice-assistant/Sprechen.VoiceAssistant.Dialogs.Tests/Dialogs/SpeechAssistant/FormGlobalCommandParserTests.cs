using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormGlobalCommandParserTestContract;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormGlobalCommandParserTests))]
public sealed class FormGlobalCommandParserTests
{
    [Fact]
    public void TryStripCommandPrefix_WhenGermanPrefixPresent_StripsPrefix()
    {
        var stripped = FormGlobalCommandParser.TryStripCommandPrefix(
            transcript: "Befehl: weiter",
            isoCode: "de",
            out var strippedTranscript);

        Assert.True(stripped);
        Assert.Equal("weiter", strippedTranscript);
    }

    [Fact]
    public void TryStripCommandPrefix_WithContractAwareOverload_WhenGermanPrefixPresent_StripsPrefix()
    {
        var contract = CreateContract();

        var stripped = FormGlobalCommandParser.TryStripCommandPrefix(
            contract,
            transcript: "Befehl: weiter",
            isoCode: "de",
            politenessLevel: PolitenessLevel.Formal,
            out var strippedTranscript);

        Assert.True(stripped);
        Assert.Equal("weiter", strippedTranscript);
    }

    [Fact]
    public void TryStripCommandPrefix_WhenSpanishPrefixPresent_StripsPrefix()
    {
        var stripped = FormGlobalCommandParser.TryStripCommandPrefix(
            transcript: "comando siguiente",
            isoCode: "es",
            out var strippedTranscript);

        Assert.True(stripped);
        Assert.Equal("siguiente", strippedTranscript);
    }

    [Fact]
    public void TryParse_WhenExactCommandMatch_ReturnsCommand()
    {
        var contract = CreateContract();

        var parsed = FormGlobalCommandParser.TryParse(
            contract,
            transcript: "weiter",
            isoCode: "de",
            politenessLevel: PolitenessLevel.Formal,
            out var commandId,
            out _);

        Assert.True(parsed);
        Assert.Equal(GlobalCommandIds.Next, commandId);
    }

    [Fact]
    public void TryParse_WhenCommandWordIsEmbeddedInOkayPrefix_ReturnsCommand()
    {
        var contract = CreateContract();

        var parsed = FormGlobalCommandParser.TryParse(
            contract,
            transcript: "okay weiter",
            isoCode: "de",
            politenessLevel: PolitenessLevel.Formal,
            out var commandId,
            out _);

        Assert.True(parsed);
        Assert.Equal(GlobalCommandIds.Next, commandId);
    }

    [Fact]
    public void IsIsolatedCommandSignal_WhenExactRepeatUtterance_ReturnsTrue()
    {
        var contract = CreateContract();

        var isIsolated = FormGlobalCommandParser.IsIsolatedCommandSignal(
            contract,
            transcript: "wiederholen",
            commandId: GlobalCommandIds.Repeat,
            isoCode: "de",
            politenessLevel: PolitenessLevel.Formal);

        Assert.True(isIsolated);
    }

    [Fact]
    public void IsIsolatedCommandSignal_WhenPolitePaddingAroundRepeatUtterance_ReturnsTrue()
    {
        var contract = CreateContract();

        var isIsolated = FormGlobalCommandParser.IsIsolatedCommandSignal(
            contract,
            transcript: "bitte wiederholen",
            commandId: GlobalCommandIds.Repeat,
            isoCode: "de",
            politenessLevel: PolitenessLevel.Formal);

        Assert.True(isIsolated);
    }

    [Fact]
    public void IsIsolatedCommandSignal_WhenRepeatIsEmbeddedInFlowingText_ReturnsFalse()
    {
        var contract = CreateContract();

        var isIsolated = FormGlobalCommandParser.IsIsolatedCommandSignal(
            contract,
            transcript: "meine adresse ist wiederholen strasse 1",
            commandId: GlobalCommandIds.Repeat,
            isoCode: "de",
            politenessLevel: PolitenessLevel.Formal);

        Assert.False(isIsolated);
    }
}
