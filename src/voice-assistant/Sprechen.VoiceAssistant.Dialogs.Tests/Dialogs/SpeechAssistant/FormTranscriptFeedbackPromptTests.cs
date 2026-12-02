using Sprechen.Mda.Contracts.V1.Catalog;
using Xunit;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormPromptTestContract;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormPromptCategoryTestCollection.Name)]
public sealed class FormTranscriptFeedbackPromptTests
{
    [Theory]
    [InlineData("de", "Entschuldigung")]
    [InlineData("en", "Sorry")]
    [InlineData("fr", "D\u00e9sol\u00e9")]
    public void GetUnrecognizedInputPrompt_ReturnsLocalizedText(string isoCode, string expectedContains)
    {
        var result = FormRecognitionFeedbackPrompts.GetUnrecognizedInputPrompt(new FormPromptContext(isoCode));

        Assert.Contains(expectedContains, result);
        Assert.False(string.IsNullOrWhiteSpace(result));
    }

    [Fact]
    public void GetAmbiguousInputVsCommandPrompt_ContainsNumberedOptions()
    {
        var result = FormRecognitionFeedbackPrompts.GetAmbiguousInputVsCommandPrompt(new FormPromptContext("de"), "weiter bitte", "weiter");

        Assert.Contains("eins", result);
        Assert.Contains("zwei", result);
        Assert.Contains("weiter bitte", result);
        Assert.Contains("weiter", result);
    }

    [Fact]
    public void GetAmbiguousInputVsCommandPrompt_WithoutCommandLabel_UsesGenericCommandOption()
    {
        var result = FormRecognitionFeedbackPrompts.GetAmbiguousInputVsCommandPrompt(new FormPromptContext("de"), "weiter bitte", null);

        Assert.Contains("eins", result);
        Assert.Contains("zwei", result);
        Assert.Contains("als Befehl", result);
    }

    [Fact]
    public void GetUnrecognizedInputPrompt_WithContractPrompt_UsesModelPrompt()
    {
        var contract = CreatePromptContract(
            FormDialogPromptIds.UnrecognizedInput,
            "Bitte aus Modell wiederholen.");

        var result = FormRecognitionFeedbackPrompts.GetUnrecognizedInputPrompt(
            new FormPromptContext(contract, "de", PolitenessLevel.Formal));

        Assert.Equal("Bitte aus Modell wiederholen.", result);
    }
}
