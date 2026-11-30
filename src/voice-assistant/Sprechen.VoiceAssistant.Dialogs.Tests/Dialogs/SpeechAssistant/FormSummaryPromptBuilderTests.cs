using Sprechen.Mda.Contracts.V1.Catalog;
using Xunit;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormPromptTestContract;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormPromptCategoryTestCollection.Name)]
public sealed class FormSummaryPromptBuilderTests
{
    [Theory]
    [InlineData("de", "Noch keine Angaben")]
    [InlineData("en", "No answers yet")]
    [InlineData("es", "Todav\u00eda")]
    public void GetEmptySummaryPrompt_ReturnsLocalizedText(string isoCode, string expectedContains)
    {
        var result = FormSummaryPromptBuilder.GetEmptySummaryPrompt(isoCode);

        Assert.Contains(expectedContains, result);
    }

    [Theory]
    [InlineData("de", "Name ist Max")]
    [InlineData("en", "Name: Max")]
    [InlineData("fr", "Name : Max")]
    [InlineData("es", "Name: Max")]
    [InlineData("it", "Name: Max")]
    public void GetSummaryValueLinePrompt_ReturnsLocalizedText(string isoCode, string expected)
    {
        var result = FormSummaryPromptBuilder.GetSummaryValueLinePrompt(isoCode, "Name", "Max");

        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData("de", "Name ist gespeichert")]
    [InlineData("en", "Name: saved")]
    [InlineData("fr", "Name : enregistr\u00e9")]
    [InlineData("es", "Name: guardado")]
    [InlineData("it", "Name: salvato")]
    public void GetSummaryStoredValueLinePrompt_ReturnsLocalizedText(string isoCode, string expected)
    {
        var result = FormSummaryPromptBuilder.GetSummaryStoredValueLinePrompt(isoCode, "Name");

        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData("de", "keine Fehler")]
    [InlineData("en", "no errors")]
    public void GetNoErrorsPrompt_ReturnsLocalizedText(string isoCode, string expectedContains)
    {
        var result = FormSummaryPromptBuilder.GetNoErrorsPrompt(isoCode);

        Assert.Contains(expectedContains, result);
    }

    [Fact]
    public void GetSummaryStoredValueLinePrompt_WithTemplate_InterpolatesFieldLabel()
    {
        var contract = CreatePromptContract(
            FormDialogPromptIds.SummaryStoredValue,
            "{{fieldLabel}}: aus Modell gespeichert.");

        var result = FormSummaryPromptBuilder.GetSummaryStoredValueLinePrompt(
            contract,
            "de",
            "Name",
            PolitenessLevel.Formal);

        Assert.Equal("Name: aus Modell gespeichert.", result);
    }

    [Fact]
    public void GetSummaryValueLinePrompt_WithTemplate_InterpolatesLabelAndValue()
    {
        var contract = CreatePromptContract(
            FormDialogPromptIds.SummaryValueLine,
            "{{fieldLabel}} => {{fieldValue}}");

        var result = FormSummaryPromptBuilder.GetSummaryValueLinePrompt(
            contract,
            "de",
            "Name",
            "Max",
            PolitenessLevel.Formal);

        Assert.Equal("Name => Max", result);
    }

    [Fact]
    public void BuildSummaryPrompt_WithMixedItems_UsesPromptBuilderForAllSummaryLines()
    {
        var contract = CreatePromptContract(
            (FormDialogPromptIds.SummaryValueLine, "{{fieldLabel}} => {{fieldValue}}"),
            (FormDialogPromptIds.SummaryStoredValue, "{{fieldLabel}} => gespeichert"));

        var result = FormSummaryPromptBuilder.BuildSummaryPrompt(
            contract,
            "de",
            PolitenessLevel.Formal,
            [
                new FormSummaryItem("field1", "Name", "Max", FormSpokenValueProjectionStatus.FullValue),
                new FormSummaryItem("field2", "PIN", SpokenValue: null, FormSpokenValueProjectionStatus.Withheld)
            ]);

        Assert.Equal("Name => Max. PIN => gespeichert", result);
    }
}
