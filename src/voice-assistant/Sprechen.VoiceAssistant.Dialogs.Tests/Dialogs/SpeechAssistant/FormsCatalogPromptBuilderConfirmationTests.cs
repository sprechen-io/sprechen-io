using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.CatalogPromptModelFixture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormsCatalogPromptBuilderCandidates;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormsCatalogPromptBuilderTestCollection.Name)]
public sealed class FormsCatalogPromptBuilderConfirmationTests
{
    [Fact]
    public void GetConfirmationPrompt_UsesPolitenessVariant()
    {
        var promptContext = CreatePromptContext(
            CreatePrompt(
                CatalogDialogPromptIds.AppConfirmation,
                ("de@formal", "FORMAL {{name}}?"),
                ("de@informal", "INFORMAL {{name}}?")));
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
