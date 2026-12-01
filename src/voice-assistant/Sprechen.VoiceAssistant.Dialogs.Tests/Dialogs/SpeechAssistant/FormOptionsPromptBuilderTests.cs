using Sprechen.Mda.Contracts.V1.Catalog;
using Xunit;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormPromptTestContract;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormPromptCategoryTestCollection.Name)]
public sealed class FormOptionsPromptBuilderTests
{
    [Theory]
    [InlineData("de", new string[0], "keine Optionen")]
    [InlineData("en", new string[0], "no options")]
    public void FormatOptionsPrompt_EmptyItems_ReturnsNoOptionsMessage(string isoCode, string[] items, string expectedContains)
    {
        var result = FormOptionsPromptBuilder.FormatOptionsPrompt(isoCode, items);

        Assert.Contains(expectedContains, result);
    }

    [Theory]
    [InlineData("de", new[] { "Rot", "Blau" }, "Zur Auswahl stehen")]
    [InlineData("en", new[] { "Red", "Blue" }, "Options are")]
    public void FormatOptionsPrompt_WithItems_ReturnsFormattedList(string isoCode, string[] items, string expectedContains)
    {
        var result = FormOptionsPromptBuilder.FormatOptionsPrompt(isoCode, items);

        Assert.Contains(expectedContains, result);
        foreach (var item in items)
        {
            Assert.Contains(item, result);
        }
    }

    [Fact]
    public void FormatOptionsPrompt_WithTemplate_InterpolatesItems()
    {
        var contract = CreatePromptContract(
            FormDialogPromptIds.OptionsList,
            "Aus Modell: {{items}}.");

        var result = FormOptionsPromptBuilder.FormatOptionsPrompt(
            contract,
            "de",
            PolitenessLevel.Formal,
            ["eins", "zwei"]);

        Assert.Equal("Aus Modell: eins, zwei.", result);
    }
}
