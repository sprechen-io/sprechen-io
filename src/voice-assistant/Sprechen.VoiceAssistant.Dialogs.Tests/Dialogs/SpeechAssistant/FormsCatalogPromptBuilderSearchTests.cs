using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.CatalogPromptModelFixture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormsCatalogPromptBuilderCandidates;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormsCatalogPromptBuilderTestCollection.Name)]
public sealed class FormsCatalogPromptBuilderSearchTests
{
    [Fact]
    public void GetSearchResultsPrompt_UsesQueryAndCountFromModel()
    {
        var promptContext = CreatePromptContext(
            CreatePrompt(CatalogDialogPromptIds.AppSearchResultsIntro, ("en", "found {{count}} for {{query}}")),
            CreatePrompt(CatalogDialogPromptIds.AppSearchResultsItem, ("en", "result {{number}} {{name}}")),
            CreatePrompt(CatalogDialogPromptIds.AppListSelectPrompt, ("en", "select")));
        var applications = new[]
        {
            CreateCandidate("alpha", "Alpha", 1),
            CreateCandidate("beta", "Beta", 2)
        };

        var result = FormsCatalogPromptBuilder.GetSearchResultsPrompt(
            promptContext,
            applications,
            "alpha",
            "en",
            PolitenessLevel.Formal);

        Assert.Equal("found 2 for alpha", result.IntroText);
        Assert.Equal(["result 1 Alpha", "result 2 Beta"], result.ItemTexts.ToArray());
        Assert.Equal("select", result.TrailingText);
        Assert.Equal("found 2 for alpha result 1 Alpha result 2 Beta select", result.Text);
    }

    [Fact]
    public void GetSearchResultsPrompt_WithCandidate_PreservesStableNumberAndEndsWithSelectionPrompt()
    {
        var promptContext = CreatePromptContext(
            CreatePrompt(CatalogDialogPromptIds.AppSearchResultsIntro, ("en", "found {{count}} for {{query}}")),
            CreatePrompt(CatalogDialogPromptIds.AppSearchResultsItem, ("en", "result {{number}} {{name}}")),
            CreatePrompt(CatalogDialogPromptIds.AppListSelectPrompt, ("en", "select")));
        var candidates = new[]
        {
            CreateCandidate("beta", "Beta Application Extended", 4)
        };

        var result = FormsCatalogPromptBuilder.GetSearchResultsPrompt(
            promptContext,
            candidates,
            "beta",
            "en",
            PolitenessLevel.Formal);

        Assert.Equal("found 1 for beta", result.IntroText);
        Assert.Equal(["result 4 Beta Application Extended"], result.ItemTexts.ToArray());
        Assert.Equal("select", result.TrailingText);
    }

    [Fact]
    public void GetNoMatchPrompt_InterpolatesNameFromModel()
    {
        var promptContext = CreatePromptContext(
            CreatePrompt(CatalogDialogPromptIds.AppNoMatch, ("en", "missing {{name}}")));

        var result = FormsCatalogPromptBuilder.CommonIntentPrompts.GetNoMatchPrompt(
            promptContext,
            "Unknown App",
            "en",
            PolitenessLevel.Formal);

        Assert.Equal("missing Unknown App", result.Text);
    }
}
