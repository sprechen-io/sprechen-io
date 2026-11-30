using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormPromptTestContract;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

public sealed class FormNavigationLanguagePromptBuilderTests
{
    [Fact]
    public void GetMissingArgumentPrompt_WithContractPrompt_InterpolatesSupportedLanguages()
    {
        var contract = CreateNavigationPromptContract(
            FormDialogPromptIds.ChangeLanguageMissingArgument,
            "Modellsprachen: {{items}}.");

        var result = FormNavigationLanguagePromptBuilder.GetMissingArgumentPrompt(
            contract,
            "de",
            "Deutsch, Englisch",
            PolitenessLevel.Formal);

        Assert.Equal("Modellsprachen: Deutsch, Englisch.", result);
    }

    [Fact]
    public void GetConfirmationPrompt_WithoutContractPrompt_UsesLanguageResolverFallback()
    {
        var result = FormNavigationLanguagePromptBuilder.GetConfirmationPrompt("de", "Deutsch");

        Assert.Contains("Deutsch", result);
        Assert.False(string.IsNullOrWhiteSpace(result));
    }
}
