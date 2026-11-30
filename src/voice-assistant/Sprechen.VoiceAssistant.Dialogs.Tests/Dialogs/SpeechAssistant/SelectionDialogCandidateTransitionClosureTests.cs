using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.SelectionRuntimeOwnerClosureFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

public sealed class SelectionDialogCandidateTransitionClosureTests
{
    [Fact]
    public void RunState_WhenVisibleReplacementChangesInitialIdentityOrOrder_FailsClosed()
    {
        var matcher = new SelectionCandidateMatcher<SelectionRuntimeOwnerTestSelection>(
            static item => item.Identifier,
            static item => item.DisplayName,
            static value => value.Trim().ToLowerInvariant());
        var alpha = new SelectionRuntimeOwnerTestSelection("alpha", "Alpha");
        var beta = new SelectionRuntimeOwnerTestSelection("beta", "Beta");
        var initial = matcher.CreateSnapshot([alpha, beta], SelectionRevision.Initial);
        var next = initial.Revision.Next();
        var invalidReplacements = new[]
        {
            SelectionCandidateSnapshot<SelectionRuntimeOwnerTestSelection>.Create(next,
            [
                SelectionCandidate<SelectionRuntimeOwnerTestSelection>.Create(
                    new SelectionRuntimeOwnerTestSelection("alpha", "Alpha"), "alpha", "Alpha", 1, next)
            ]),
            SelectionCandidateSnapshot<SelectionRuntimeOwnerTestSelection>.Create(next,
            [
                SelectionCandidate<SelectionRuntimeOwnerTestSelection>.Create(alpha, "renamed-id", "Alpha", 1, next)
            ]),
            SelectionCandidateSnapshot<SelectionRuntimeOwnerTestSelection>.Create(next,
            [
                SelectionCandidate<SelectionRuntimeOwnerTestSelection>.Create(alpha, "alpha", "Renamed Alpha", 1, next)
            ]),
            SelectionCandidateSnapshot<SelectionRuntimeOwnerTestSelection>.Create(next,
            [
                SelectionCandidate<SelectionRuntimeOwnerTestSelection>.Create(alpha, "alpha", "Alpha", 2, next)
            ]),
            SelectionCandidateSnapshot<SelectionRuntimeOwnerTestSelection>.Create(next,
            [
                SelectionCandidate<SelectionRuntimeOwnerTestSelection>.Create(beta, "beta", "Beta", 2, next),
                SelectionCandidate<SelectionRuntimeOwnerTestSelection>.Create(alpha, "alpha", "Alpha", 1, next)
            ])
        };

        foreach (var replacement in invalidReplacements)
        {
            var state = new SelectionDialogRunState<SelectionRuntimeOwnerTestSelection>(
                initial,
                initialListeningTranscript: null);
            state.CompleteAnnouncement();
            var step = new SelectionDialogIntentStep<SelectionRuntimeOwnerTestSelection>(
                SelectionDialogPhase.Listening,
                SelectionDialogCandidateTransition<SelectionRuntimeOwnerTestSelection>.ReplaceVisible(replacement),
                spokenPrompt: null);
            Assert.Throws<SelectionCandidateStateException>(() =>
                state.ApplySelectionDecision(PassThroughDecision(step), policyPrompt: null));
            Assert.Same(initial, state.VisibleCandidates);
        }
    }

    [Fact]
    public void RunState_WhenTerminalStepDoesNotClearCandidateContext_FailsBeforePhaseChange()
    {
        var matcher = CreateStringMatcher();
        var initial = matcher.CreateSnapshot(["alpha", "beta"], SelectionRevision.Initial);
        var state = new SelectionDialogRunState<string>(initial, initialListeningTranscript: null);
        state.CompleteAnnouncement();
        var invalidTerminal = new SelectionDialogIntentStep<string>(
            SelectionDialogPhase.Completed,
            SelectionDialogCandidateTransition<string>.Preserve(),
            spokenPrompt: null,
            SelectionDialogCompletionReason.UserCancelled);

        var exception = Assert.Throws<SelectionCandidateStateException>(() =>
            state.ApplySelectionDecision(PassThroughDecision(invalidTerminal), policyPrompt: null));

        Assert.Contains("must clear", exception.Message, StringComparison.Ordinal);
        Assert.Equal(SelectionDialogPhase.Listening, state.Phase);
        Assert.Null(state.SelectedCandidate);

        var validTerminal = new SelectionDialogIntentStep<string>(
            SelectionDialogPhase.Completed,
            SelectionDialogCandidateTransition<string>.ClearTerminal(),
            spokenPrompt: null,
            SelectionDialogCompletionReason.UserCancelled);
        state.ApplySelectionDecision(PassThroughDecision(validTerminal), policyPrompt: null);
        Assert.Equal(SelectionDialogPhase.Completed, state.Phase);
        Assert.Null(state.ActiveAmbiguity);
        Assert.Null(state.SelectedCandidate);
    }

    private static SelectionConfirmationTransitionDecision<TSelection> PassThroughDecision<TSelection>(
        SelectionDialogIntentStep<TSelection> step)
        where TSelection : class
        => new(
            SelectionConfirmationTransitionKind.PassThroughSelection,
            step,
            ExpectedCandidate: null,
            ExpectedRevision: null,
            NextStage: null,
            PromptKind: null,
            ConsumesRepairFailure: false,
            ResetsRecoverableFailure: true);
}
