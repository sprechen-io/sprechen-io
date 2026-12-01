using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.CatalogPromptModelFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormSelectionPromptBuilderTestCollection.Name)]
public sealed class FormSelectionPromptBuilderPrerequisiteTests
{
    [Fact]
    public void GetPrerequisitesNotMetPrompt_InterpolatesMissingPrerequisites()
    {
        var promptContext = CreatePromptContext(
            CreatePrompt(
                CatalogDialogPromptIds.FormPrerequisitesNotMet,
                ("en", "form {{name}} needs {{missingPrerequisites}}")));
        var form = new FormInfo("target", "Target", ["first", "second"]);

        var prompt = FormSelectionPromptBuilder.GetPrerequisitesNotMetPrompt(
            promptContext,
            form,
            ["Form A", "Form B"],
            "en",
            PolitenessLevel.Formal);

        Assert.Equal("form Target needs Form A, Form B", prompt.Text);
    }
}
