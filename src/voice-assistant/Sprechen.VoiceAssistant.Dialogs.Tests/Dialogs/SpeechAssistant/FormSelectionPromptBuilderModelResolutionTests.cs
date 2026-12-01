using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.CatalogPromptModelFixture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormSelectionPromptBuilderCandidates;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormSelectionPromptBuilderTestCollection.Name)]
public sealed class FormSelectionPromptBuilderModelResolutionTests
{
    [Fact]
    public void GetListPrompt_FailsClosedWhenModelPromptMissing()
    {
        var promptContext = CreatePromptContext();
        var forms = new[]
        {
            CreateCandidate("a", "Alpha", 1),
            CreateCandidate("b", "Beta", 2)
        };

        Assert.Throws<ModeledVoiceResourcePromptException>(
            () => FormSelectionPromptBuilder.GetListPrompt(promptContext, forms, "de", PolitenessLevel.Informal));
    }

    [Fact]
    public void CategoryOwners_UseModelPromptResolverDirectly()
    {
        var promptContext = CreatePromptContext(
            CreatePrompt(CatalogDialogPromptIds.FormListIntro, ("en", "intro {{count}}")),
            CreatePrompt(CatalogDialogPromptIds.FormListItem, ("en", "item {{number}} {{name}}")),
            CreatePrompt(CatalogDialogPromptIds.FormListSelectPrompt, ("en", "select")),
            CreatePrompt(CatalogDialogPromptIds.FormHelp, ("en", "help text")));
        var forms = new[]
        {
            CreateCandidate("a", "Alpha", 1)
        };

        var inventoryPrompt = new FormSelectionInventoryPromptBuilder().GetListPrompt(
            promptContext,
            forms,
            "en",
            PolitenessLevel.Formal);
        var commonPrompt = new SelectionCommonIntentPromptBuilder<FormInfo>(
            FormSelectionPromptBuilder.CommonIntentPromptIds,
            form => form.DisplayName).GetHelpPrompt(
            promptContext,
            "en",
            PolitenessLevel.Formal);

        Assert.Equal("intro 1 item 1 Alpha select", inventoryPrompt.Text);
        Assert.Equal("help text", commonPrompt.Text);
    }
}
