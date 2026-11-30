using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormSelectionPromptBuilderCandidates;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.SelectionConfirmationRenderingFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormSelectionPromptBuilderTestCollection.Name)]
public sealed class FormSelectionPromptBuilderConfirmationTests
{
    [Fact]
    public void GetConfirmationRepeatPrompt_UsesPolitenessVariant()
    {
        var promptContext = CreateGermanRegisterPromptContext(
            CatalogDialogPromptIds.FormConfirmationRepeat,
            "FORMAL",
            "INFORMAL");

        var formal = FormSelectionPromptBuilder.CommonIntentPrompts.GetConfirmationRepeatPrompt(promptContext, "de", PolitenessLevel.Formal);
        var informal = FormSelectionPromptBuilder.CommonIntentPrompts.GetConfirmationRepeatPrompt(promptContext, "de", PolitenessLevel.Informal);

        Assert.Equal("FORMAL", formal.Text);
        Assert.Equal("INFORMAL", informal.Text);
    }

    [Theory]
    [MemberData(nameof(Locales), MemberType = typeof(SelectionConfirmationRenderingFixture))]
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
