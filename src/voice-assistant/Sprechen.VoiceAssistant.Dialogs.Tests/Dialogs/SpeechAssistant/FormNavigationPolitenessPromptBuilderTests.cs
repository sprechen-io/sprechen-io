using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormPromptTestContract;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

public sealed class FormNavigationPolitenessPromptBuilderTests
{
    [Fact]
    public void GetUnsupportedPrompt_WithContractPrompt_InterpolatesSupportedOptions()
    {
        var contract = CreateNavigationPromptContract(
            FormDialogPromptIds.ChangePolitenessUnsupported,
            "Modelloptionen: {{items}}.");

        var result = FormNavigationPolitenessPromptBuilder.GetUnsupportedPrompt(
            contract,
            "de",
            "formal, informell",
            PolitenessLevel.Formal);

        Assert.Equal("Modelloptionen: formal, informell.", result);
    }

    [Fact]
    public void GetAlreadySelectedPrompt_FallbackInterpolatesPolitenessLabel()
    {
        var result = FormNavigationPolitenessPromptBuilder.GetAlreadySelectedPrompt("de", "formell");

        Assert.Contains("formell", result);
        Assert.False(string.IsNullOrWhiteSpace(result));
    }
}
