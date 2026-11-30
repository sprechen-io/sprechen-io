using Sprechen.Mda.Contracts.V1.FormContracts;
using Xunit;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormPromptCategoryTestCollection.Name)]
public sealed class FormInputModeFeedbackPromptTests
{
    [Fact]
    public void GetInputModeChangedPrompt_ForSpelling_ReturnsSpellingFeedback()
    {
        var result = FormInputFeedbackPromptBuilder.GetInputModeChangedPrompt("de", InputMode.Spelling);

        Assert.Contains("Buchstabiermodus", result);
    }

    [Fact]
    public void GetInputModeChangedPrompt_ForVoice_ReturnsVoiceFeedback()
    {
        var result = FormInputFeedbackPromptBuilder.GetInputModeChangedPrompt("de", InputMode.Voice);

        Assert.Contains("Spracheingabe", result);
    }

    [Fact]
    public void GetInputModeChangedPrompt_ForKeyboard_ReturnsKeyboardFeedback()
    {
        var result = FormInputFeedbackPromptBuilder.GetInputModeChangedPrompt("de", InputMode.Keyboard);

        Assert.Contains("Tastatureingabe", result);
    }

    [Fact]
    public void GetInputModeChangedPrompt_ForLiteral_ReturnsLiteralFeedback()
    {
        var result = FormInputFeedbackPromptBuilder.GetInputModeChangedPrompt("de", InputMode.Literal);

        Assert.Contains("W\u00f6rtlichmodus", result);
    }

    [Fact]
    public void GetLiteralModeCommandBlockedPrompt_ExplainsLiteralOff()
    {
        var result = FormInputFeedbackPromptBuilder.GetLiteralModeCommandBlockedPrompt("de");

        Assert.Contains("Befehle blockiert", result);
        Assert.Contains("w\u00f6rtlich aus", result);
    }

    [Fact]
    public void GetVoiceInputForbiddenPrompt_WithFallbackMentionsFallback()
    {
        var result = FormInputFeedbackPromptBuilder.GetVoiceInputForbiddenPrompt("de", "die Tastatur");

        Assert.Contains("Spracheingabe deaktiviert", result);
        Assert.Contains("die Tastatur", result);
    }

    [Fact]
    public void GetSilentInputOfferPrompt_WithFallbackMentionsFallback()
    {
        var result = FormInputFeedbackPromptBuilder.GetSilentInputOfferPrompt("de", "die Tastatur");

        Assert.Contains("sensible Angaben", result);
        Assert.Contains("die Tastatur", result);
    }

    [Theory]
    [InlineData("fr", SensitiveDataPolicyDefaults.SilentInputFallbackKeyboard, "clavier")]
    [InlineData("es", SensitiveDataPolicyDefaults.SilentInputFallbackKeyboard, "teclado")]
    [InlineData("it", SensitiveDataPolicyDefaults.SilentInputFallbackBraille, "braille")]
    public void GetSilentInputFallbackLabel_SupportsAdditionalLanguages(string isoCode, string fallback, string expectedPart)
    {
        var label = FormInputFeedbackPromptBuilder.GetSilentInputFallbackLabel(isoCode, fallback);

        Assert.NotNull(label);
        Assert.Contains(expectedPart, label!, StringComparison.OrdinalIgnoreCase);
    }
}
