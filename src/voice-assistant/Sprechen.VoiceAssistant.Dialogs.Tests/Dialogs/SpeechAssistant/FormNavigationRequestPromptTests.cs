using Xunit;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormPromptCategoryTestCollection.Name)]
public sealed class FormNavigationRequestPromptTests
{
    [Theory]
    [InlineData("de", "Namen des Feldes")]
    [InlineData("en", "name of the field")]
    public void GetJumpToMissingArgumentPrompt_ReturnsLocalizedText(string isoCode, string expectedContains)
    {
        var result = FormNavigationSwitchPromptBuilder.GetJumpToMissingArgumentPrompt(isoCode, Sprechen.Mda.Contracts.V1.Catalog.PolitenessLevel.Formal);

        Assert.Contains(expectedContains, result);
    }

    [Theory]
    [InlineData("de", "nicht gefunden")]
    [InlineData("en", "couldn't find")]
    public void GetJumpToNotFoundPrompt_ReturnsLocalizedText(string isoCode, string expectedContains)
    {
        var result = FormNavigationSwitchPromptBuilder.GetJumpToNotFoundPrompt(isoCode);

        Assert.Contains(expectedContains, result);
    }

    [Theory]
    [InlineData("de", "nur ein Formular")]
    [InlineData("en", "only one form")]
    public void GetSingleFormOnlyPrompt_ReturnsLocalizedText(string isoCode, string expectedContains)
    {
        var result = FormNavigationSwitchPromptBuilder.GetSingleFormOnlyPrompt(isoCode);

        Assert.Contains(expectedContains, result);
    }

    [Theory]
    [InlineData("de", "nicht gefunden")]
    [InlineData("en", "couldn't find")]
    public void GetFormNotFoundPrompt_ReturnsLocalizedText(string isoCode, string expectedContains)
    {
        var result = FormNavigationSwitchPromptBuilder.GetFormNotFoundPrompt(isoCode);

        Assert.Contains(expectedContains, result);
    }

    [Theory]
    [InlineData("fr", "formulaire")]
    [InlineData("es", "formulario")]
    [InlineData("it", "modulo")]
    public void GetSingleFormOnlyPrompt_SupportsAdditionalLanguages(string isoCode, string expectedContains)
    {
        var result = FormNavigationSwitchPromptBuilder.GetSingleFormOnlyPrompt(isoCode);

        Assert.Contains(expectedContains, result, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("de", "TestForm", "bereits")]
    [InlineData("en", "TestForm", "already")]
    public void GetAlreadyOnFormPrompt_ReturnsLocalizedTextWithFormName(string isoCode, string formName, string expectedContains)
    {
        var result = FormNavigationSwitchPromptBuilder.GetAlreadyOnFormPrompt(isoCode, formName, Sprechen.Mda.Contracts.V1.Catalog.PolitenessLevel.Formal);

        Assert.Contains(expectedContains, result);
        Assert.Contains(formName, result);
    }

    [Theory]
    [InlineData("de", "Kontaktformular", "Wechsle")]
    [InlineData("en", "Contact Form", "Switching")]
    public void GetSwitchFormConfirmationPrompt_ReturnsLocalizedTextWithFormName(string isoCode, string formName, string expectedContains)
    {
        var result = FormNavigationSwitchPromptBuilder.GetSwitchFormConfirmationPrompt(isoCode, formName);

        Assert.Contains(expectedContains, result);
        Assert.Contains(formName, result);
        Assert.Contains("?", result);
    }
}
