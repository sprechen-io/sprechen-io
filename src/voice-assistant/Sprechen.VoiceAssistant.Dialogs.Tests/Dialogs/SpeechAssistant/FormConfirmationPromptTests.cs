using Sprechen.Mda.Contracts.V1.Catalog;
using Xunit;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormPromptTestContract;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormPromptCategoryTestCollection.Name)]
public sealed class FormConfirmationPromptTests
{
    [Theory]
    [InlineData("de", "abbrechen")]
    [InlineData("en", "cancel")]
    public void GetCancelConfirmationPrompt_ReturnsLocalizedText(string isoCode, string expectedContains)
    {
        var result = FormConfirmationPromptBuilder.GetCancelConfirmationPrompt(isoCode, Sprechen.Mda.Contracts.V1.Catalog.PolitenessLevel.Formal);

        Assert.Contains(expectedContains, result);
        Assert.Contains("?", result);
    }

    [Fact]
    public void GetCancelConfirmationPrompt_InformalGerman_UsesDuAddressing()
    {
        var result = FormConfirmationPromptBuilder.GetCancelConfirmationPrompt("de", Sprechen.Mda.Contracts.V1.Catalog.PolitenessLevel.Informal);

        Assert.Contains("M\u00f6chtest du", result);
    }

    [Fact]
    public void GetReparableConfirmationPrompt_IncludesOptions()
    {
        var result = FormConfirmationPromptBuilder.GetReparableConfirmationPrompt(
            "de",
            "Name",
            "Max",
            includesValue: true);

        Assert.Contains("Name ist Max", result);
        Assert.Contains("\u00fcbernehmen", result);
        Assert.Contains("\u00e4ndern", result);
        Assert.Contains("buchstabieren", result);
    }

    [Fact]
    public void GetReparableSpellBackConfirmationPrompt_SpellsValueAndOffersAlternative()
    {
        var result = FormConfirmationPromptBuilder.GetReparableSpellBackConfirmationPrompt(
            "de",
            "Name",
            "Markus",
            "Martha, Anton, Richard, Kaufmann, Ulrich, Samuel",
            "Marcus");

        Assert.Contains("Name ist Markus", result);
        Assert.Contains("Martha, Anton, Richard, Kaufmann, Ulrich, Samuel", result);
        Assert.Contains("Marcus", result);
        Assert.Contains("buchstabieren", result);
    }

    [Theory]
    [InlineData("en", "Marcus")]
    [InlineData("fr", "Marcus")]
    [InlineData("es", "Marcus")]
    [InlineData("it", "Marcus")]
    public void GetReparableSpellBackConfirmationPrompt_SupportsAdditionalLanguages(string isoCode, string expectedAlternative)
    {
        var result = FormConfirmationPromptBuilder.GetReparableSpellBackConfirmationPrompt(
            isoCode,
            "Name",
            "Markus",
            "Martha, Anton, Richard, Kaufmann, Ulrich, Samuel",
            expectedAlternative);

        Assert.Contains("Martha, Anton, Richard, Kaufmann, Ulrich, Samuel", result);
        Assert.Contains(expectedAlternative, result, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("fr", "accepter")]
    [InlineData("es", "aceptar")]
    [InlineData("it", "accettare")]
    public void GetReparableConfirmationPrompt_SupportsAdditionalLanguages(string isoCode, string expectedCommandWord)
    {
        var result = FormConfirmationPromptBuilder.GetReparableConfirmationPrompt(
            isoCode,
            "Name",
            "Max",
            includesValue: true);

        Assert.Contains(expectedCommandWord, result, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void GetCancelRefractoryPrompt_ReturnsLocalizedText()
    {
        var result = FormConfirmationPromptBuilder.GetCancelRefractoryPrompt("de");

        Assert.Contains("gerade angefragt", result);
    }

    [Fact]
    public void GetReparableConfirmationPrompt_WithTemplate_InterpolatesConfirmationPrefix()
    {
        var contract = CreatePromptContract(
            FormDialogPromptIds.ReparableConfirmation,
            "{{confirmationPrefix}}. Modell-Bestätigung.");

        var result = FormConfirmationPromptBuilder.GetReparableConfirmationPrompt(
            contract,
            "de",
            "Name",
            "Max",
            includesValue: true,
            PolitenessLevel.Formal);

        Assert.Equal("Name ist Max. Modell-Bestätigung.", result);
    }
}
