using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.CatalogPromptModelFixture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormSelectionPromptBuilderCandidates;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormSelectionPromptBuilderTestCollection.Name)]
public sealed class FormSelectionPromptBuilderInventoryTests
{
    [Theory]
    [InlineData("de", "DE-LISTE 2")]
    [InlineData("en", "EN-LIST 2")]
    [InlineData("fr", "FR-LISTE 2")]
    [InlineData("es", "ES-LISTA 2")]
    [InlineData("it", "IT-LISTA 2")]
    public void GetListPrompt_UsesModelPromptAcrossSupportedLanguages(string isoCode, string expectedIntro)
    {
        var promptContext = CreatePromptContext(
            CreatePrompt(
                CatalogDialogPromptIds.FormListIntro,
                ("de", "DE-LISTE {{count}}"),
                ("en", "EN-LIST {{count}}"),
                ("fr", "FR-LISTE {{count}}"),
                ("es", "ES-LISTA {{count}}"),
                ("it", "IT-LISTA {{count}}")),
            CreatePrompt(
                CatalogDialogPromptIds.FormListItem,
                ("de", "DE-ELEM {{number}} {{name}}"),
                ("en", "EN-ITEM {{number}} {{name}}"),
                ("fr", "FR-ELEM {{number}} {{name}}"),
                ("es", "ES-ELEM {{number}} {{name}}"),
                ("it", "IT-ELEM {{number}} {{name}}")),
            CreatePrompt(
                CatalogDialogPromptIds.FormListSelectPrompt,
                ("de", "DE-WAHL"),
                ("en", "EN-SELECT"),
                ("fr", "FR-CHOIX"),
                ("es", "ES-SELEC"),
                ("it", "IT-SCELTA")));

        var forms = new[]
        {
            CreateCandidate("a", "Alpha", 1),
            CreateCandidate("b", "Beta", 2)
        };

        var prompt = FormSelectionPromptBuilder.GetListPrompt(promptContext, forms, isoCode, PolitenessLevel.Formal);

        Assert.Contains(expectedIntro, prompt.IntroText ?? string.Empty);
        Assert.Contains("Alpha", prompt.Text);
        Assert.Contains("Beta", prompt.Text);
        Assert.Equal(2, prompt.ItemTexts.Length);
        Assert.NotNull(prompt.TrailingText);
    }

    [Fact]
    public void GetListPrompt_WithCandidates_PreservesStableGappedNumbersAndFullNames()
    {
        var promptContext = CreatePromptContext(
            CreatePrompt(CatalogDialogPromptIds.FormListIntro, ("en", "intro {{count}}")),
            CreatePrompt(CatalogDialogPromptIds.FormListItem, ("en", "item {{number}} {{name}}")),
            CreatePrompt(CatalogDialogPromptIds.FormListSelectPrompt, ("en", "select")));
        var candidates = new[]
        {
            CreateCandidate("alpha", "Alpha Form", 2),
            CreateCandidate("beta", "Beta Form Extended", 4)
        };

        var prompt = FormSelectionPromptBuilder.GetListPrompt(
            promptContext,
            candidates,
            "en",
            PolitenessLevel.Formal);

        Assert.Equal("intro 2", prompt.IntroText);
        Assert.Equal(["item 2 Alpha Form", "item 4 Beta Form Extended"], prompt.ItemTexts.ToArray());
        Assert.Equal("select", prompt.TrailingText);
    }

    [Theory]
    [InlineData("de", "DE-INFORMAL")]
    [InlineData("fr", "FR-INFORMAL")]
    [InlineData("es", "ES-INFORMAL")]
    [InlineData("it", "IT-INFORMAL")]
    public void GetListPrompt_UsesInformalPromptVariantAcrossEveryTuVousLanguage(string isoCode, string expectedTrailingText)
    {
        var promptContext = CreatePromptContext(
            CreatePrompt(CatalogDialogPromptIds.FormListIntro, (isoCode, "intro {{count}}")),
            CreatePrompt(CatalogDialogPromptIds.FormListItem, (isoCode, "item {{number}} {{name}}")),
            CreatePrompt(
                CatalogDialogPromptIds.FormListSelectPrompt,
                (isoCode, "FORMAL"),
                ($"{isoCode}@informal", expectedTrailingText)));

        var forms = new[]
        {
            CreateCandidate("a", "Alpha", 1)
        };

        var prompt = FormSelectionPromptBuilder.GetListPrompt(promptContext, forms, isoCode, PolitenessLevel.Informal);

        Assert.Equal(expectedTrailingText, prompt.TrailingText);
    }
}
