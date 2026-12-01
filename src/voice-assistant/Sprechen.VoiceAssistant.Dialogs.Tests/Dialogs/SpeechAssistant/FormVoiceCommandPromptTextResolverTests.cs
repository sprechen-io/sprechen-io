using System.Collections.Immutable;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Speech.TestDoubles;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

public sealed class FormVoiceCommandPromptTextResolverTests
{
    private readonly FormVoiceCommandPromptTextResolver _resolver = new();

    [Fact]
    public void Resolve_WhenPromptIdsMatchModelPrompts_ReturnsTrimmedLocalizedTexts()
    {
        var contract = CreateContract();

        var prompts = _resolver.Resolve(
            contract,
            ImmutableArray.Create("prompt.main", " ", "PROMPT.SECOND", "missing"),
            "de",
            new VoiceDialogSettings());

        Assert.Equal(["Erster Prompt", "Zweiter Prompt"], prompts.ToArray());
    }

    [Fact]
    public void Resolve_WhenContractHasNoVoicePrompts_ReturnsEmpty()
    {
        var contract = CreateContract();
        contract.Projections = null;

        var prompts = _resolver.Resolve(
            contract,
            ImmutableArray.Create("prompt.main"),
            "de",
            new VoiceDialogSettings());

        Assert.Empty(prompts);
    }

    private static FormContract CreateContract()
        => GermanFormTestBuilder.CreatePromptContract(
            ("prompt.main", " Erster Prompt "),
            ("prompt.second", "Zweiter Prompt"));
}
