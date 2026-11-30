using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.CatalogPromptModelFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class SelectionConfirmationRenderingAssertions
{
    internal static void AssertRenders<TSelection>(
        SelectionCommonIntentPromptBuilder<TSelection> prompts,
        (
            string ExplicitAuthorization,
            string VerificationUnavailable,
            string InitialConfirmationHelp,
            string ExplicitAuthorizationHelp,
            string ConfidenceFaultRetryHelp,
            string NotOpenedReselect,
            string VerificationFailedTerminal,
            string RepairExhaustedTerminal,
            string CaptureFailedTerminal,
            string ListIntro,
            string ListItem
        ) promptIds,
        Func<string, string, int, SelectionCandidate<TSelection>> createCandidate,
        ((string Id, string Label) First, (string Id, string Label) Selected, (string Id, string Label) Last) candidates,
        (string IsoCode, PolitenessLevel Politeness, string TextKey, string Marker) locale)
        where TSelection : class
    {
        var (isoCode, politenessLevel, registerAwareTextKey, expectedRegisterMarker) = locale;
        var neutralMarker = $"{isoCode.ToUpperInvariant()}-NEUTRAL";
        var promptContext = CreatePromptContext(
            CreatePrompt(
                promptIds.ExplicitAuthorization,
                (registerAwareTextKey, $"{expectedRegisterMarker}-AUTH {{{{name}}}} {{{{number}}}}")),
            CreatePrompt(
                promptIds.VerificationUnavailable,
                (registerAwareTextKey, $"{expectedRegisterMarker}-UNAVAILABLE {{{{name}}}} {{{{number}}}}")),
            CreatePrompt(
                promptIds.InitialConfirmationHelp,
                (registerAwareTextKey, $"{expectedRegisterMarker}-HELP-INITIAL {{{{name}}}}")),
            CreatePrompt(
                promptIds.ExplicitAuthorizationHelp,
                (registerAwareTextKey, $"{expectedRegisterMarker}-HELP-EXPLICIT {{{{name}}}} {{{{number}}}}")),
            CreatePrompt(
                promptIds.ConfidenceFaultRetryHelp,
                (registerAwareTextKey, $"{expectedRegisterMarker}-HELP-FAULT {{{{name}}}} {{{{number}}}}")),
            CreatePrompt(
                promptIds.NotOpenedReselect,
                (registerAwareTextKey, $"{expectedRegisterMarker}-RESELECT {{{{name}}}}")),
            CreatePrompt(
                promptIds.VerificationFailedTerminal,
                (isoCode, $"{neutralMarker}-VERIFICATION-TERMINAL {{{{name}}}}")),
            CreatePrompt(
                promptIds.RepairExhaustedTerminal,
                (isoCode, $"{neutralMarker}-REPAIR-TERMINAL {{{{name}}}}")),
            CreatePrompt(
                promptIds.CaptureFailedTerminal,
                (isoCode, $"{neutralMarker}-CAPTURE-TERMINAL")),
            CreatePrompt(
                promptIds.ListIntro,
                (isoCode, $"{neutralMarker}-LIST {{{{count}}}}")),
            CreatePrompt(
                promptIds.ListItem,
                (isoCode, $"{neutralMarker}-ITEM {{{{number}}}} {{{{name}}}}")));
        var (first, selected, last) = candidates;
        var retainedCandidates = SelectionCandidateSnapshot<TSelection>.Create(
            SelectionRevision.Initial,
            [
                createCandidate(first.Id, first.Label, 2),
                createCandidate(selected.Id, selected.Label, 7),
                createCandidate(last.Id, last.Label, 9)
            ]);
        var candidate = retainedCandidates[1];

        var authorization = prompts.GetExplicitAuthorizationPrompt(
            promptContext, candidate, isoCode, politenessLevel);
        var verificationUnavailable = prompts.GetVerificationUnavailablePrompt(
            promptContext, candidate, isoCode, politenessLevel);
        var initialHelp = prompts.GetContextualConfirmationHelpPrompt(
            promptContext, candidate, SelectionConfirmationCaptureStage.Initial, isoCode, politenessLevel);
        var explicitHelp = prompts.GetContextualConfirmationHelpPrompt(
            promptContext, candidate, SelectionConfirmationCaptureStage.ExplicitAuthorization, isoCode, politenessLevel);
        var confidenceFaultHelp = prompts.GetContextualConfirmationHelpPrompt(
            promptContext, candidate, SelectionConfirmationCaptureStage.ConfidenceFaultRetry, isoCode, politenessLevel);
        var notOpenedReselect = prompts.GetNotOpenedReselectPrompt(
            promptContext, candidate, isoCode, politenessLevel);
        var verificationFailedTerminal = prompts.GetVerificationFailedTerminalPrompt(
            promptContext, candidate, isoCode, politenessLevel);
        var repairExhaustedTerminal = prompts.GetRepairExhaustedTerminalPrompt(
            promptContext, candidate, isoCode, politenessLevel);
        var captureFailedTerminal = prompts.GetCaptureFailedTerminalPrompt(
            promptContext, isoCode, politenessLevel);
        var confirmationList = prompts.GetConfirmationListPrompt(
            promptContext, retainedCandidates, authorization, isoCode, politenessLevel);

        Assert.Equal($"{expectedRegisterMarker}-AUTH {selected.Label} 7", authorization.Text);
        Assert.Equal($"{expectedRegisterMarker}-UNAVAILABLE {selected.Label} 7", verificationUnavailable.Text);
        Assert.Equal($"{expectedRegisterMarker}-HELP-INITIAL {selected.Label}", initialHelp.Text);
        Assert.Equal($"{expectedRegisterMarker}-HELP-EXPLICIT {selected.Label} 7", explicitHelp.Text);
        Assert.Equal($"{expectedRegisterMarker}-HELP-FAULT {selected.Label} 7", confidenceFaultHelp.Text);
        Assert.Equal($"{expectedRegisterMarker}-RESELECT {selected.Label}", notOpenedReselect.Text);
        Assert.Equal($"{neutralMarker}-VERIFICATION-TERMINAL {selected.Label}", verificationFailedTerminal.Text);
        Assert.Equal($"{neutralMarker}-REPAIR-TERMINAL {selected.Label}", repairExhaustedTerminal.Text);
        Assert.Equal($"{neutralMarker}-CAPTURE-TERMINAL", captureFailedTerminal.Text);
        Assert.Equal($"{neutralMarker}-LIST 3", confirmationList.IntroText);
        Assert.Equal(
            [
                $"{neutralMarker}-ITEM 2 {first.Label}",
                $"{neutralMarker}-ITEM 7 {selected.Label}",
                $"{neutralMarker}-ITEM 9 {last.Label}"
            ],
            confirmationList.ItemTexts.ToArray());
        Assert.Equal(authorization.Text, confirmationList.TrailingText);
        Assert.Equal(
            $"{neutralMarker}-LIST 3 {neutralMarker}-ITEM 2 {first.Label} " +
            $"{neutralMarker}-ITEM 7 {selected.Label} " +
            $"{neutralMarker}-ITEM 9 {last.Label} {authorization.Text}",
            confirmationList.Text);
    }
}
