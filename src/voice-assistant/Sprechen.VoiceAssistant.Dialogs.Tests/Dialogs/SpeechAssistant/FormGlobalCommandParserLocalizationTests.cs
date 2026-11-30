using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Identifiers;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormGlobalCommandParserTestContract;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormGlobalCommandParserTests))]
public sealed class FormGlobalCommandParserLocalizationTests
{
    [Fact]
    public void TryParse_WhenLocalizedUtteranceUsesInformalVariant_ResolvesByPoliteness()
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
                            ["de@formal"] = "status",
                            ["de@informal"] = "wo stehe ich"
                        }
                    ]
                }
            ]);

        var parsed = FormGlobalCommandParser.TryParse(
            contract,
            transcript: "wo stehe ich",
            isoCode: "de",
            politenessLevel: PolitenessLevel.Informal,
            out var commandId,
            out var argument);

        Assert.True(parsed);
        Assert.Equal(GlobalCommandIds.Status, commandId);
        Assert.Null(argument);
    }

    [Fact]
    public void TryParse_WhenFallbackContainsEditCommand_ParsesEditValueCommand()
    {
        var contract = CreateContract();

        var parsed = FormGlobalCommandParser.TryParse(
            contract,
            transcript: "korrigieren",
            isoCode: "de",
            politenessLevel: PolitenessLevel.Formal,
            out var commandId,
            out var argument);

        Assert.True(parsed);
        Assert.Equal(GlobalCommandIds.EditValue, commandId);
        Assert.Null(argument);
    }

    [Fact]
    public void TryParse_WhenFallbackContainsFrenchEditCommand_ParsesEditValueCommand()
    {
        var contract = CreateContract();

        var parsed = FormGlobalCommandParser.TryParse(
            contract,
            transcript: "modifier",
            isoCode: "fr",
            politenessLevel: PolitenessLevel.Formal,
            out var commandId,
            out var argument);

        Assert.True(parsed);
        Assert.Equal(GlobalCommandIds.EditValue, commandId);
        Assert.Null(argument);
    }

    [Fact]
    public void TryParse_WhenFallbackContainsChangeLanguageCommand_ParsesChangeLanguage()
    {
        var contract = CreateContract();

        var parsed = FormGlobalCommandParser.TryParse(
            contract,
            transcript: "change language",
            isoCode: "en",
            politenessLevel: PolitenessLevel.Formal,
            out var commandId,
            out var argument);

        Assert.True(parsed);
        Assert.Equal(GlobalCommandIds.ChangeLanguage, commandId);
        Assert.Null(argument);
    }

    [Fact]
    public void TryParse_WhenChangeLanguageCommandContainsTarget_ExtractsArgument()
    {
        var contract = CreateContract();

        var parsed = FormGlobalCommandParser.TryParse(
            contract,
            transcript: "change language to english please",
            isoCode: "en",
            politenessLevel: PolitenessLevel.Formal,
            out var commandId,
            out var argument);

        Assert.True(parsed);
        Assert.Equal(GlobalCommandIds.ChangeLanguage, commandId);
        Assert.Equal("to english", argument);
    }

    [Fact]
    public void TryParse_WhenFallbackContainsChangePolitenessCommand_ParsesChangePoliteness()
    {
        var contract = CreateContract();

        var parsed = FormGlobalCommandParser.TryParse(
            contract,
            transcript: "anrede wechseln",
            isoCode: "de",
            politenessLevel: PolitenessLevel.Formal,
            out var commandId,
            out var argument);

        Assert.True(parsed);
        Assert.Equal(GlobalCommandIds.ChangePoliteness, commandId);
        Assert.Null(argument);
    }

    [Fact]
    public void TryParse_WhenChangePolitenessCommandContainsTarget_ExtractsArgument()
    {
        var contract = CreateContract();

        var parsed = FormGlobalCommandParser.TryParse(
            contract,
            transcript: "change politeness to informal please",
            isoCode: "en",
            politenessLevel: PolitenessLevel.Formal,
            out var commandId,
            out var argument);

        Assert.True(parsed);
        Assert.Equal(GlobalCommandIds.ChangePoliteness, commandId);
        Assert.Equal("to informal", argument);
    }

    [Fact]
    public void ResolveCommandLabel_WhenSpokenFormIsMissing_IgnoresUtteranceArray()
    {
        var contract = CreateContract(
            [
                new GlobalCommandDefinition
                {
                    CommandId = CommandId.From(GlobalCommandIds.Next),
                    Utterances =
                    [
                        new LocalizedText
                        {
                            ["de"] = "weiter",
                            ["fr"] = "continuer"
                        }
                    ]
                }
            ]);
        contract.SupportedLanguages = ["de", "en", "fr"];

        var label = FormGlobalCommandParser.ResolveCommandLabel(
            contract,
            GlobalCommandIds.Next,
            "fr",
            PolitenessLevel.Formal);

        Assert.Null(label);
    }

    [Fact]
    public void ResolveCommandLabel_WhenSpokenFormIsMissing_DoesNotFallBackToFirstUtterance()
    {
        var contract = CreateContract();

        var label = FormGlobalCommandParser.ResolveCommandLabel(
            contract,
            GlobalCommandIds.Next,
            "it",
            PolitenessLevel.Formal);

        Assert.Null(label);
    }
}
