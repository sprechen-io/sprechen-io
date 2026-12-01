using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormsCatalogPromptBuilderCandidates;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.SelectionConfirmationRenderingFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormsCatalogPromptBuilderTestCollection.Name)]
public sealed class FormsCatalogPromptBuilderConfirmationTests
{
    [Fact]
    public void GetConfirmationPrompt_UsesPolitenessVariant()
    {
        var promptContext = CreateGermanRegisterPromptContext(
            CatalogDialogPromptIds.AppConfirmation,
            "FORMAL {{name}}?",
            "INFORMAL {{name}}?");
        var application = CreateApplication("Test App");

        var formal = FormsCatalogPromptBuilder.CommonIntentPrompts.GetConfirmationPrompt(
            promptContext,
            application,
            "de",
            PolitenessLevel.Formal);
        var informal = FormsCatalogPromptBuilder.CommonIntentPrompts.GetConfirmationPrompt(
            promptContext,
            application,
            "de",
            PolitenessLevel.Informal);

        Assert.Equal("FORMAL Test App?", formal.Text);
        Assert.Equal("INFORMAL Test App?", informal.Text);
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
            FormsCatalogPromptBuilder.CommonIntentPrompts,
            (
                CatalogDialogPromptIds.AppExplicitAuthorization,
                CatalogDialogPromptIds.AppVerificationUnavailable,
                CatalogDialogPromptIds.AppInitialConfirmationHelp,
                CatalogDialogPromptIds.AppExplicitAuthorizationHelp,
                CatalogDialogPromptIds.AppConfidenceFaultRetryHelp,
                CatalogDialogPromptIds.AppNotOpenedReselect,
                CatalogDialogPromptIds.AppVerificationFailedTerminal,
                CatalogDialogPromptIds.AppRepairExhaustedTerminal,
                CatalogDialogPromptIds.AppCaptureFailedTerminal,
                CatalogDialogPromptIds.AppListIntro,
                CatalogDialogPromptIds.AppListItem
            ),
            CreateCandidate,
            (
                ("first-app", "First App"),
                ("integrity-app", "Integrity App"),
                ("last-app", "Last App")
            ),
            (isoCode, politenessLevel, registerAwareTextKey, expectedRegisterMarker));
    }

    private static ApplicationInfo CreateApplication(string displayName)
    {
        return new ApplicationInfo("app-id", displayName, "desc", []);
    }
}
