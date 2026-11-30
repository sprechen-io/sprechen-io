using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.CatalogPromptModelFixture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormSelectionPromptBuilderCandidates;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormSelectionPromptBuilderTestCollection.Name)]
public sealed class FormSelectionPromptBuilderConfirmationTests
{
    [Fact]
    public void GetConfirmationRepeatPrompt_UsesPolitenessVariant()
    {
        var promptContext = CreatePromptContext(
            CreatePrompt(
                CatalogDialogPromptIds.FormConfirmationRepeat,
                ("de@formal", "FORMAL"),
                ("de@informal", "INFORMAL")));

        var formal = FormSelectionPromptBuilder.CommonIntentPrompts.GetConfirmationRepeatPrompt(promptContext, "de", PolitenessLevel.Formal);
        var informal = FormSelectionPromptBuilder.CommonIntentPrompts.GetConfirmationRepeatPrompt(promptContext, "de", PolitenessLevel.Informal);

        Assert.Equal("FORMAL", formal.Text);
        Assert.Equal("INFORMAL", informal.Text);
    }

    [Theory]
    [InlineData("de", PolitenessLevel.Formal, "de@formal", "DE-FORMAL")]
    [InlineData("de", PolitenessLevel.Informal, "de@informal", "DE-INFORMAL")]
    [InlineData("en", PolitenessLevel.Formal, "en", "EN")]
    [InlineData("en", PolitenessLevel.Informal, "en", "EN")]
    [InlineData("fr", PolitenessLevel.Formal, "fr", "FR-FORMAL")]
    [InlineData("fr", PolitenessLevel.Informal, "fr@informal", "FR-INFORMAL")]
    [InlineData("es", PolitenessLevel.Formal, "es", "ES-FORMAL")]
    [InlineData("es", PolitenessLevel.Informal, "es@informal", "ES-INFORMAL")]
    [InlineData("it", PolitenessLevel.Formal, "it", "IT-FORMAL")]
    [InlineData("it", PolitenessLevel.Informal, "it@informal", "IT-INFORMAL")]
    public void SelectionIntegrityPrompts_UseModeledIdsPlaceholdersAndRegister(
        string isoCode,
        PolitenessLevel politenessLevel,
        string registerAwareTextKey,
        string expectedRegisterMarker)
    {
        SelectionConfirmationRenderingAssertions.AssertRenders(
            FormSelectionPromptBuilder.CommonIntentPrompts,
            (
                CatalogDialogPromptIds.FormExplicitAuthorization,
                CatalogDialogPromptIds.FormVerificationUnavailable,
                CatalogDialogPromptIds.FormInitialConfirmationHelp,
                CatalogDialogPromptIds.FormExplicitAuthorizationHelp,
                CatalogDialogPromptIds.FormConfidenceFaultRetryHelp,
                CatalogDialogPromptIds.FormNotOpenedReselect,
                CatalogDialogPromptIds.FormVerificationFailedTerminal,
                CatalogDialogPromptIds.FormRepairExhaustedTerminal,
                CatalogDialogPromptIds.FormCaptureFailedTerminal,
                CatalogDialogPromptIds.FormListIntro,
                CatalogDialogPromptIds.FormListItem
            ),
            CreateCandidate,
            (
                ("first-form", "First Form"),
                ("integrity-form", "Integrity Form"),
                ("last-form", "Last Form")
            ),
            (isoCode, politenessLevel, registerAwareTextKey, expectedRegisterMarker));
    }
}
