using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.CatalogPromptModelFixture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormsCatalogPromptBuilderCandidates;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormsCatalogPromptBuilderTestCollection.Name)]
public sealed class FormsCatalogPromptBuilderModelResolutionTests
{
    [Fact]
    public void StaticPromptMethods_FailClosedWhenModelPromptMissing()
    {
        var promptContext = CreatePromptContext();

        Assert.Throws<ModeledVoiceResourcePromptException>(
            () => FormsCatalogPromptBuilder.CommonIntentPrompts.GetNoInputPrompt(promptContext, "de", PolitenessLevel.Formal));
        Assert.Throws<ModeledVoiceResourcePromptException>(
            () => FormsCatalogPromptBuilder.CommonIntentPrompts.GetNoItemsPrompt(promptContext, "en", PolitenessLevel.Formal));
        Assert.Throws<ModeledVoiceResourcePromptException>(
            () => FormsCatalogPromptBuilder.GetNoSearchResultsPrompt(promptContext, "query", "fr", PolitenessLevel.Formal));
    }

    [Fact]
    public void CategoryOwners_UseModelPromptResolverDirectly()
    {
        var promptContext = CreatePromptContext(
            CreatePrompt(CatalogDialogPromptIds.AppListIntro, ("en", "intro {{count}}")),
            CreatePrompt(CatalogDialogPromptIds.AppListItem, ("en", "item {{number}} {{name}}")),
            CreatePrompt(CatalogDialogPromptIds.AppListSelectPrompt, ("en", "select")),
            CreatePrompt(CatalogDialogPromptIds.AppSearchResultsIntro, ("en", "found {{query}}")),
            CreatePrompt(CatalogDialogPromptIds.AppSearchResultsItem, ("en", "result {{number}} {{name}}")),
            CreatePrompt(CatalogDialogPromptIds.AppHelp, ("en", "help text")));
        var applications = new[]
        {
            CreateCandidate("alpha", "Alpha", 1)
        };

        var inventoryPrompt = new FormsCatalogInventoryPromptBuilder().GetListPrompt(
            promptContext,
            applications,
            "en",
            PolitenessLevel.Formal);
        var searchPrompt = new FormsCatalogSearchPromptBuilder().GetSearchResultsPrompt(
            promptContext,
            applications,
            "alpha",
            "en",
            PolitenessLevel.Formal);
        var commonPrompt = new SelectionCommonIntentPromptBuilder<ApplicationInfo>(
            FormsCatalogPromptBuilder.CommonIntentPromptIds,
            app => app.DisplayName).GetHelpPrompt(
            promptContext,
            "en",
            PolitenessLevel.Formal);

        Assert.Equal("intro 1 item 1 Alpha select", inventoryPrompt.Text);
        Assert.Equal("found alpha result 1 Alpha select", searchPrompt.Text);
        Assert.Equal("help text", commonPrompt.Text);
    }
}
