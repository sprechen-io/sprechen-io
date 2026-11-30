using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.CatalogPromptModelFixture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormsCatalogPromptBuilderCandidates;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormsCatalogPromptBuilderTestCollection.Name)]
public sealed class FormsCatalogPromptBuilderInventoryTests
{
    [Theory]
    [InlineData("de", "DE-EIN")]
    [InlineData("en", "EN-SINGLE")]
    [InlineData("fr", "FR-UN")]
    [InlineData("es", "ES-UNO")]
    [InlineData("it", "IT-UNO")]
    public void GetAnnouncingPrompt_UsesModelPromptAcrossSupportedLanguages(string isoCode, string expectedPrefix)
    {
        var promptContext = CreatePromptContext(
            CreatePrompt(
                CatalogDialogPromptIds.AppAnnouncingSingle,
                ("de", "DE-EIN {{name}}"),
                ("en", "EN-SINGLE {{name}}"),
                ("fr", "FR-UN {{name}}"),
                ("es", "ES-UNO {{name}}"),
                ("it", "IT-UNO {{name}}")));
        var applications = new[] { CreateCandidate("app-id", "Test App", 1) };

        var result = FormsCatalogPromptBuilder.GetAnnouncingPrompt(
            promptContext,
            applications,
            isoCode,
            PolitenessLevel.Formal);

        Assert.Contains(expectedPrefix, result.Text);
        Assert.Contains("Test App", result.Text);
    }

    [Fact]
    public void GetListPrompt_UsesTemplateParametersFromModel()
    {
        var promptContext = CreatePromptContext(
            CreatePrompt(CatalogDialogPromptIds.AppListIntro, ("en", "intro {{count}}")),
            CreatePrompt(CatalogDialogPromptIds.AppListItem, ("en", "item {{number}} {{name}}")),
            CreatePrompt(CatalogDialogPromptIds.AppListSelectPrompt, ("en", "select")));
        var applications = new[]
        {
            CreateCandidate("alpha", "Alpha", 1),
            CreateCandidate("beta", "Beta", 2)
        };

        var result = FormsCatalogPromptBuilder.GetListPrompt(
            promptContext,
            applications,
            "en",
            PolitenessLevel.Formal);

        Assert.Equal("intro 2", result.IntroText);
        Assert.Equal(["item 1 Alpha", "item 2 Beta"], result.ItemTexts.ToArray());
        Assert.Equal("select", result.TrailingText);
        Assert.Equal("intro 2 item 1 Alpha item 2 Beta select", result.Text);
    }

    [Fact]
    public void GetListPrompt_WithCandidates_PreservesStableGappedNumbersAndFullNames()
    {
        var promptContext = CreatePromptContext(
            CreatePrompt(CatalogDialogPromptIds.AppListIntro, ("en", "intro {{count}}")),
            CreatePrompt(CatalogDialogPromptIds.AppListItem, ("en", "item {{number}} {{name}}")),
            CreatePrompt(CatalogDialogPromptIds.AppListSelectPrompt, ("en", "select")));
        var candidates = new[]
        {
            CreateCandidate("alpha", "Alpha Application", 2),
            CreateCandidate("beta", "Beta Application Extended", 4)
        };

        var result = FormsCatalogPromptBuilder.GetListPrompt(
            promptContext,
            candidates,
            "en",
            PolitenessLevel.Formal);

        Assert.Equal("intro 2", result.IntroText);
        Assert.Equal(
            ["item 2 Alpha Application", "item 4 Beta Application Extended"],
            result.ItemTexts.ToArray());
        Assert.Equal("select", result.TrailingText);
    }

    [Theory]
    [InlineData("de", "DE-INFORMAL")]
    [InlineData("fr", "FR-INFORMAL")]
    [InlineData("es", "ES-INFORMAL")]
    [InlineData("it", "IT-INFORMAL")]
    public void GetListPrompt_UsesInformalPromptVariantAcrossEveryTuVousLanguage(string isoCode, string expectedTrailingText)
    {
        var promptContext = CreatePromptContext(
            CreatePrompt(CatalogDialogPromptIds.AppListIntro, (isoCode, "intro {{count}}")),
            CreatePrompt(CatalogDialogPromptIds.AppListItem, (isoCode, "item {{number}} {{name}}")),
            CreatePrompt(
                CatalogDialogPromptIds.AppListSelectPrompt,
                (isoCode, "FORMAL"),
                ($"{isoCode}@informal", expectedTrailingText)));
        var applications = new[]
        {
            CreateCandidate("alpha", "Alpha", 1)
        };

        var result = FormsCatalogPromptBuilder.GetListPrompt(
            promptContext,
            applications,
            isoCode,
            PolitenessLevel.Informal);

        Assert.Equal(expectedTrailingText, result.TrailingText);
    }

    [Fact]
    public void GetAnnouncingPrompt_ForMultipleApplications_AnnouncesInventoryBeforeSelection()
    {
        var promptContext = CreatePromptContext(
            CreatePrompt(CatalogDialogPromptIds.AppAnnouncingMultiple, ("en", "there are {{count}}")),
            CreatePrompt(CatalogDialogPromptIds.AppListItem, ("en", "item {{number}} {{name}}")),
            CreatePrompt(CatalogDialogPromptIds.AppListSelectPrompt, ("en", "select")));
        var applications = new[]
        {
            CreateCandidate("alpha", "Alpha", 1),
            CreateCandidate("beta", "Beta", 2)
        };

        var result = FormsCatalogPromptBuilder.GetAnnouncingPrompt(
            promptContext,
            applications,
            "en",
            PolitenessLevel.Formal);

        Assert.Equal("there are 2", result.IntroText);
        Assert.Equal(["item 1 Alpha", "item 2 Beta"], result.ItemTexts.ToArray());
        Assert.Equal("select", result.TrailingText);
        Assert.Equal("there are 2 item 1 Alpha item 2 Beta select", result.Text);
    }
}
