using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Identifiers;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormGlobalCommandParserTestContract;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormGlobalCommandParserTests))]
public sealed class FormGlobalCommandParserCommandCatalogTests
{
    [Fact]
    public void TryParse_WhenCommandModelIdIsUnknown_FallsBackToDefaultCatalog()
    {
        var contract = CreateContract();
        contract.Projections!.Voice!.Hints!.CommandModelId = "voice.unknown.v1";

        var parsed = FormGlobalCommandParser.TryParse(
            contract,
            transcript: "weiter",
            isoCode: "de",
            politenessLevel: PolitenessLevel.Formal,
            out var commandId,
            out var argument);

        Assert.True(parsed);
        Assert.Equal(GlobalCommandIds.Next, commandId);
        Assert.Null(argument);
    }

    [Fact]
    public void TryParse_WhenFormOverrideUsesExistingCommandId_ReplacesBaselineUtterances()
    {
        var contract = CreateContract(
            [
                new GlobalCommandDefinition
                {
                    CommandId = CommandId.From(GlobalCommandIds.Status),
                    Utterances =
                    [
                        new LocalizedText
                        {
                            ["de"] = "lagebericht"
                        }
                    ]
                }
            ]);

        var overriddenParsed = FormGlobalCommandParser.TryParse(
            contract,
            transcript: "lagebericht",
            isoCode: "de",
            politenessLevel: PolitenessLevel.Formal,
            out var overriddenCommandId,
            out var overriddenArgument);

        var baselineParsed = FormGlobalCommandParser.TryParse(
            contract,
            transcript: "status",
            isoCode: "de",
            politenessLevel: PolitenessLevel.Formal,
            out var baselineCommandId,
            out var baselineArgument);

        Assert.True(overriddenParsed);
        Assert.Equal(GlobalCommandIds.Status, overriddenCommandId);
        Assert.Null(overriddenArgument);
        Assert.False(baselineParsed);
        Assert.Equal(string.Empty, baselineCommandId);
        Assert.Null(baselineArgument);
    }

    [Fact]
    public void TryParse_WhenFormOverrideDefinesSameCommandTwice_LastDefinitionWins()
    {
        var contract = CreateContract(
            [
                new GlobalCommandDefinition
                {
                    CommandId = CommandId.From(GlobalCommandIds.Status),
                    Utterances =
                    [
                        new LocalizedText
                        {
                            ["de"] = "alter status"
                        }
                    ]
                },
                new GlobalCommandDefinition
                {
                    CommandId = CommandId.From(GlobalCommandIds.Status),
                    Utterances =
                    [
                        new LocalizedText
                        {
                            ["de"] = "neuer status"
                        }
                    ]
                }
            ]);

        var lastParsed = FormGlobalCommandParser.TryParse(
            contract,
            transcript: "neuer status",
            isoCode: "de",
            politenessLevel: PolitenessLevel.Formal,
            out var lastCommandId,
            out var lastArgument);

        var firstParsed = FormGlobalCommandParser.TryParse(
            contract,
            transcript: "alter status",
            isoCode: "de",
            politenessLevel: PolitenessLevel.Formal,
            out var firstCommandId,
            out var firstArgument);

        Assert.True(lastParsed);
        Assert.Equal(GlobalCommandIds.Status, lastCommandId);
        Assert.Null(lastArgument);
        Assert.False(firstParsed);
        Assert.Equal(string.Empty, firstCommandId);
        Assert.Null(firstArgument);
    }

    [Fact]
    public void TryParse_WhenFormOverrideDisablesBaselineCommand_DisablesCommandForForm()
    {
        var contract = CreateContract(
            [
                new GlobalCommandDefinition
                {
                    CommandId = CommandId.From(GlobalCommandIds.Status),
                    Enabled = false,
                    Utterances =
                    [
                        new LocalizedText
                        {
                            ["de"] = "status"
                        }
                    ]
                }
            ]);

        var parsed = FormGlobalCommandParser.TryParse(
            contract,
            transcript: "status",
            isoCode: "de",
            politenessLevel: PolitenessLevel.Formal,
            out var commandId,
            out var argument);

        Assert.False(parsed);
        Assert.Equal(string.Empty, commandId);
        Assert.Null(argument);
    }
}
