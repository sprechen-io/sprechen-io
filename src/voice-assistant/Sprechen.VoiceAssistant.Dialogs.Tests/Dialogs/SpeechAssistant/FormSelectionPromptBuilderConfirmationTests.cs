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
        var neutralMarker = $"{isoCode.ToUpperInvariant()}-NEUTRAL";
        var promptContext = CreatePromptContext(
            CreatePrompt(
                CatalogDialogPromptIds.FormExplicitAuthorization,
                (registerAwareTextKey, $"{expectedRegisterMarker}-AUTH {{{{name}}}} {{{{number}}}}")),
            CreatePrompt(
                CatalogDialogPromptIds.FormVerificationUnavailable,
                (registerAwareTextKey, $"{expectedRegisterMarker}-UNAVAILABLE {{{{name}}}} {{{{number}}}}")),
            CreatePrompt(
                CatalogDialogPromptIds.FormInitialConfirmationHelp,
                (registerAwareTextKey, $"{expectedRegisterMarker}-HELP-INITIAL {{{{name}}}}")),
            CreatePrompt(
                CatalogDialogPromptIds.FormExplicitAuthorizationHelp,
                (registerAwareTextKey, $"{expectedRegisterMarker}-HELP-EXPLICIT {{{{name}}}} {{{{number}}}}")),
            CreatePrompt(
                CatalogDialogPromptIds.FormConfidenceFaultRetryHelp,
                (registerAwareTextKey, $"{expectedRegisterMarker}-HELP-FAULT {{{{name}}}} {{{{number}}}}")),
            CreatePrompt(
                CatalogDialogPromptIds.FormNotOpenedReselect,
                (registerAwareTextKey, $"{expectedRegisterMarker}-RESELECT {{{{name}}}}")),
            CreatePrompt(
                CatalogDialogPromptIds.FormVerificationFailedTerminal,
                (isoCode, $"{neutralMarker}-VERIFICATION-TERMINAL {{{{name}}}}")),
            CreatePrompt(
                CatalogDialogPromptIds.FormRepairExhaustedTerminal,
                (isoCode, $"{neutralMarker}-REPAIR-TERMINAL {{{{name}}}}")),
            CreatePrompt(
                CatalogDialogPromptIds.FormCaptureFailedTerminal,
                (isoCode, $"{neutralMarker}-CAPTURE-TERMINAL")),
            CreatePrompt(
                CatalogDialogPromptIds.FormListIntro,
                (isoCode, $"{neutralMarker}-LIST {{{{count}}}}")),
            CreatePrompt(
                CatalogDialogPromptIds.FormListItem,
                (isoCode, $"{neutralMarker}-ITEM {{{{number}}}} {{{{name}}}}")));
        var retainedCandidates = SelectionCandidateSnapshot<FormInfo>.Create(
            SelectionRevision.Initial,
            [
                CreateCandidate("first-form", "First Form", 2),
                CreateCandidate("integrity-form", "Integrity Form", 7),
                CreateCandidate("last-form", "Last Form", 9)
            ]);
        var candidate = retainedCandidates[1];

        var authorization = FormSelectionPromptBuilder.CommonIntentPrompts.GetExplicitAuthorizationPrompt(
            promptContext,
            candidate,
            isoCode,
            politenessLevel);
        var verificationUnavailable = FormSelectionPromptBuilder.CommonIntentPrompts.GetVerificationUnavailablePrompt(
            promptContext,
            candidate,
            isoCode,
            politenessLevel);
        var initialHelp = FormSelectionPromptBuilder.CommonIntentPrompts.GetContextualConfirmationHelpPrompt(
            promptContext,
            candidate,
            SelectionConfirmationCaptureStage.Initial,
            isoCode,
            politenessLevel);
        var explicitHelp = FormSelectionPromptBuilder.CommonIntentPrompts.GetContextualConfirmationHelpPrompt(
            promptContext,
            candidate,
            SelectionConfirmationCaptureStage.ExplicitAuthorization,
            isoCode,
            politenessLevel);
        var confidenceFaultHelp = FormSelectionPromptBuilder.CommonIntentPrompts.GetContextualConfirmationHelpPrompt(
            promptContext,
            candidate,
            SelectionConfirmationCaptureStage.ConfidenceFaultRetry,
            isoCode,
            politenessLevel);
        var notOpenedReselect = FormSelectionPromptBuilder.CommonIntentPrompts.GetNotOpenedReselectPrompt(
            promptContext,
            candidate,
            isoCode,
            politenessLevel);
        var verificationFailedTerminal = FormSelectionPromptBuilder.CommonIntentPrompts.GetVerificationFailedTerminalPrompt(
            promptContext,
            candidate,
            isoCode,
            politenessLevel);
        var repairExhaustedTerminal = FormSelectionPromptBuilder.CommonIntentPrompts.GetRepairExhaustedTerminalPrompt(
            promptContext,
            candidate,
            isoCode,
            politenessLevel);
        var captureFailedTerminal = FormSelectionPromptBuilder.CommonIntentPrompts.GetCaptureFailedTerminalPrompt(
            promptContext,
            isoCode,
            politenessLevel);
        var confirmationList = FormSelectionPromptBuilder.CommonIntentPrompts.GetConfirmationListPrompt(
            promptContext,
            retainedCandidates,
            authorization,
            isoCode,
            politenessLevel);

        Assert.Equal($"{expectedRegisterMarker}-AUTH Integrity Form 7", authorization.Text);
        Assert.Equal($"{expectedRegisterMarker}-UNAVAILABLE Integrity Form 7", verificationUnavailable.Text);
        Assert.Equal($"{expectedRegisterMarker}-HELP-INITIAL Integrity Form", initialHelp.Text);
        Assert.Equal($"{expectedRegisterMarker}-HELP-EXPLICIT Integrity Form 7", explicitHelp.Text);
        Assert.Equal($"{expectedRegisterMarker}-HELP-FAULT Integrity Form 7", confidenceFaultHelp.Text);
        Assert.Equal($"{expectedRegisterMarker}-RESELECT Integrity Form", notOpenedReselect.Text);
        Assert.Equal($"{neutralMarker}-VERIFICATION-TERMINAL Integrity Form", verificationFailedTerminal.Text);
        Assert.Equal($"{neutralMarker}-REPAIR-TERMINAL Integrity Form", repairExhaustedTerminal.Text);
        Assert.Equal($"{neutralMarker}-CAPTURE-TERMINAL", captureFailedTerminal.Text);
        Assert.Equal($"{neutralMarker}-LIST 3", confirmationList.IntroText);
        Assert.Equal(
            [
                $"{neutralMarker}-ITEM 2 First Form",
                $"{neutralMarker}-ITEM 7 Integrity Form",
                $"{neutralMarker}-ITEM 9 Last Form"
            ],
            confirmationList.ItemTexts.ToArray());
        Assert.Equal(authorization.Text, confirmationList.TrailingText);
        Assert.Equal(
            $"{neutralMarker}-LIST 3 {neutralMarker}-ITEM 2 First Form " +
            $"{neutralMarker}-ITEM 7 Integrity Form " +
            $"{neutralMarker}-ITEM 9 Last Form {authorization.Text}",
            confirmationList.Text);
    }
}
