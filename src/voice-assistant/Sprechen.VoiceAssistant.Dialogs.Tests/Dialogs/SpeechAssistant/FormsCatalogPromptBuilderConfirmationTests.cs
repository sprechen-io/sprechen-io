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
        var neutralMarker = $"{isoCode.ToUpperInvariant()}-NEUTRAL";
        var promptContext = CreatePromptContext(
            CreatePrompt(
                CatalogDialogPromptIds.AppExplicitAuthorization,
                (registerAwareTextKey, $"{expectedRegisterMarker}-AUTH {{{{name}}}} {{{{number}}}}")),
            CreatePrompt(
                CatalogDialogPromptIds.AppVerificationUnavailable,
                (registerAwareTextKey, $"{expectedRegisterMarker}-UNAVAILABLE {{{{name}}}} {{{{number}}}}")),
            CreatePrompt(
                CatalogDialogPromptIds.AppInitialConfirmationHelp,
                (registerAwareTextKey, $"{expectedRegisterMarker}-HELP-INITIAL {{{{name}}}}")),
            CreatePrompt(
                CatalogDialogPromptIds.AppExplicitAuthorizationHelp,
                (registerAwareTextKey, $"{expectedRegisterMarker}-HELP-EXPLICIT {{{{name}}}} {{{{number}}}}")),
            CreatePrompt(
                CatalogDialogPromptIds.AppConfidenceFaultRetryHelp,
                (registerAwareTextKey, $"{expectedRegisterMarker}-HELP-FAULT {{{{name}}}} {{{{number}}}}")),
            CreatePrompt(
                CatalogDialogPromptIds.AppNotOpenedReselect,
                (registerAwareTextKey, $"{expectedRegisterMarker}-RESELECT {{{{name}}}}")),
            CreatePrompt(
                CatalogDialogPromptIds.AppVerificationFailedTerminal,
                (isoCode, $"{neutralMarker}-VERIFICATION-TERMINAL {{{{name}}}}")),
            CreatePrompt(
                CatalogDialogPromptIds.AppRepairExhaustedTerminal,
                (isoCode, $"{neutralMarker}-REPAIR-TERMINAL {{{{name}}}}")),
            CreatePrompt(
                CatalogDialogPromptIds.AppCaptureFailedTerminal,
                (isoCode, $"{neutralMarker}-CAPTURE-TERMINAL")),
            CreatePrompt(
                CatalogDialogPromptIds.AppListIntro,
                (isoCode, $"{neutralMarker}-LIST {{{{count}}}}")),
            CreatePrompt(
                CatalogDialogPromptIds.AppListItem,
                (isoCode, $"{neutralMarker}-ITEM {{{{number}}}} {{{{name}}}}")));
        var retainedCandidates = SelectionCandidateSnapshot<ApplicationInfo>.Create(
            SelectionRevision.Initial,
            [
                CreateCandidate("first-app", "First App", 2),
                CreateCandidate("integrity-app", "Integrity App", 7),
                CreateCandidate("last-app", "Last App", 9)
            ]);
        var candidate = retainedCandidates[1];

        var authorization = FormsCatalogPromptBuilder.CommonIntentPrompts.GetExplicitAuthorizationPrompt(
            promptContext,
            candidate,
            isoCode,
            politenessLevel);
        var verificationUnavailable = FormsCatalogPromptBuilder.CommonIntentPrompts.GetVerificationUnavailablePrompt(
            promptContext,
            candidate,
            isoCode,
            politenessLevel);
        var initialHelp = FormsCatalogPromptBuilder.CommonIntentPrompts.GetContextualConfirmationHelpPrompt(
            promptContext,
            candidate,
            SelectionConfirmationCaptureStage.Initial,
            isoCode,
            politenessLevel);
        var explicitHelp = FormsCatalogPromptBuilder.CommonIntentPrompts.GetContextualConfirmationHelpPrompt(
            promptContext,
            candidate,
            SelectionConfirmationCaptureStage.ExplicitAuthorization,
            isoCode,
            politenessLevel);
        var confidenceFaultHelp = FormsCatalogPromptBuilder.CommonIntentPrompts.GetContextualConfirmationHelpPrompt(
            promptContext,
            candidate,
            SelectionConfirmationCaptureStage.ConfidenceFaultRetry,
            isoCode,
            politenessLevel);
        var notOpenedReselect = FormsCatalogPromptBuilder.CommonIntentPrompts.GetNotOpenedReselectPrompt(
            promptContext,
            candidate,
            isoCode,
            politenessLevel);
        var verificationFailedTerminal = FormsCatalogPromptBuilder.CommonIntentPrompts.GetVerificationFailedTerminalPrompt(
            promptContext,
            candidate,
            isoCode,
            politenessLevel);
        var repairExhaustedTerminal = FormsCatalogPromptBuilder.CommonIntentPrompts.GetRepairExhaustedTerminalPrompt(
            promptContext,
            candidate,
            isoCode,
            politenessLevel);
        var captureFailedTerminal = FormsCatalogPromptBuilder.CommonIntentPrompts.GetCaptureFailedTerminalPrompt(
            promptContext,
            isoCode,
            politenessLevel);
        var confirmationList = FormsCatalogPromptBuilder.CommonIntentPrompts.GetConfirmationListPrompt(
            promptContext,
            retainedCandidates,
            authorization,
            isoCode,
            politenessLevel);

        Assert.Equal($"{expectedRegisterMarker}-AUTH Integrity App 7", authorization.Text);
        Assert.Equal($"{expectedRegisterMarker}-UNAVAILABLE Integrity App 7", verificationUnavailable.Text);
        Assert.Equal($"{expectedRegisterMarker}-HELP-INITIAL Integrity App", initialHelp.Text);
        Assert.Equal($"{expectedRegisterMarker}-HELP-EXPLICIT Integrity App 7", explicitHelp.Text);
        Assert.Equal($"{expectedRegisterMarker}-HELP-FAULT Integrity App 7", confidenceFaultHelp.Text);
        Assert.Equal($"{expectedRegisterMarker}-RESELECT Integrity App", notOpenedReselect.Text);
        Assert.Equal($"{neutralMarker}-VERIFICATION-TERMINAL Integrity App", verificationFailedTerminal.Text);
        Assert.Equal($"{neutralMarker}-REPAIR-TERMINAL Integrity App", repairExhaustedTerminal.Text);
        Assert.Equal($"{neutralMarker}-CAPTURE-TERMINAL", captureFailedTerminal.Text);
        Assert.Equal($"{neutralMarker}-LIST 3", confirmationList.IntroText);
        Assert.Equal(
            [
                $"{neutralMarker}-ITEM 2 First App",
                $"{neutralMarker}-ITEM 7 Integrity App",
                $"{neutralMarker}-ITEM 9 Last App"
            ],
            confirmationList.ItemTexts.ToArray());
        Assert.Equal(authorization.Text, confirmationList.TrailingText);
        Assert.Equal(
            $"{neutralMarker}-LIST 3 {neutralMarker}-ITEM 2 First App " +
            $"{neutralMarker}-ITEM 7 Integrity App " +
            $"{neutralMarker}-ITEM 9 Last App {authorization.Text}",
            confirmationList.Text);
    }

    private static ApplicationInfo CreateApplication(string displayName)
    {
        return new ApplicationInfo("app-id", displayName, "desc", []);
    }
}
