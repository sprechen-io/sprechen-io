using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.SelectionDialogRunStateFixture;
using TestSelection = System.Tuple<string, string>;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

public sealed class SelectionDialogRunStateTests
{
    [Fact]
    public void ApplySelectionDecision_BeginsCandidateBoundInitialConfirmation()
    {
        var policy = CreatePolicy();
        var state = CreateRunState();
        var selected = state.VisibleCandidates[0];

        BeginConfirmation(state, policy, candidateIndex: 0);

        Assert.Equal(SelectionDialogPhase.Confirming, state.Phase);
        Assert.Same(selected, state.SelectedCandidate);
        Assert.Equal(SelectionCandidateResolutionKind.PartialName, state.SelectedResolutionKind);
        Assert.Equal(SelectionConfirmationCaptureStage.Initial, state.ConfirmationCaptureStage);
        Assert.Equal(0, state.ConfirmationCaptureCount);
        Assert.Equal(0, state.ConfirmationRepairFailureCount);
        Assert.Equal(0, state.RecoverableFailureCount);
        Assert.Equal(Prompt().Text, state.ActiveConfirmationPrompt?.Text);
    }

    [Theory]
    [InlineData(SelectionDialogPhase.Announcing)]
    [InlineData(SelectionDialogPhase.Confirming)]
    [InlineData(SelectionDialogPhase.Completed)]
    [InlineData(SelectionDialogPhase.Launch)]
    public void ApplySelectionDecision_RejectsNonListeningPhaseWithoutMutation(
        SelectionDialogPhase unsupportedPhase)
    {
        var policy = CreatePolicy();
        var state = CreateRunStateAtPhase(policy, unsupportedPhase);
        var candidate = state.VisibleCandidates[0];
        var proposed = new SelectionDialogIntentStep<TestSelection>(
            SelectionDialogPhase.Launch,
            SelectionDialogCandidateTransition<TestSelection>.SelectUnique(
                candidate,
                SelectionCandidateResolutionKind.PartialName),
            spokenPrompt: null);
        var decision = policy.EvaluateSelection(proposed, ConfirmThreshold, state.CreateTurnSnapshot());
        var selectedBefore = state.SelectedCandidate;
        var stageBefore = state.ConfirmationCaptureStage;
        var captureCountBefore = state.ConfirmationCaptureCount;
        var recoverableCountBefore = state.RecoverableFailureCount;
        var completionBefore = state.CompletionReason;

        Assert.Throws<SelectionCandidateStateException>(() =>
            state.ApplySelectionDecision(decision, PromptFor(decision)));

        Assert.Equal(unsupportedPhase, state.Phase);
        Assert.Same(selectedBefore, state.SelectedCandidate);
        Assert.Equal(stageBefore, state.ConfirmationCaptureStage);
        Assert.Equal(captureCountBefore, state.ConfirmationCaptureCount);
        Assert.Equal(recoverableCountBefore, state.RecoverableFailureCount);
        Assert.Equal(completionBefore, state.CompletionReason);
    }

    [Fact]
    public void ApplySelectionDecision_CompletedStepWithoutReasonFailsBeforeMutation()
    {
        var state = CreateRunState();
        var step = new SelectionDialogIntentStep<TestSelection>(
            SelectionDialogPhase.Completed,
            SelectionDialogCandidateTransition<TestSelection>.ClearTerminal(),
            spokenPrompt: null);
        var decision = PassThroughDecision(step);

        Assert.Throws<SelectionCandidateStateException>(() =>
            state.ApplySelectionDecision(decision, policyPrompt: null));

        Assert.Equal(SelectionDialogPhase.Listening, state.Phase);
        Assert.Null(state.CompletionReason);
        Assert.Null(state.SelectedCandidate);
        Assert.Null(state.ConfirmationCaptureStage);
        Assert.Equal(0, state.ConfirmationCaptureCount);
        Assert.Equal(0, state.RecoverableFailureCount);
    }

    [Fact]
    public void ApplySelectionDecision_LaunchStepWithSpokenPromptFailsBeforeMutation()
    {
        var policy = CreatePolicy();
        var state = CreateRunState();
        var visibleBefore = state.VisibleCandidates;
        var candidate = state.VisibleCandidates[0];
        var proposed = new SelectionDialogIntentStep<TestSelection>(
            SelectionDialogPhase.Launch,
            SelectionDialogCandidateTransition<TestSelection>.SelectUnique(
                candidate,
                SelectionCandidateResolutionKind.ExactName),
            Prompt());
        var decision = policy.EvaluateSelection(
            proposed,
            AcceptThreshold,
            state.CreateTurnSnapshot());

        Assert.Throws<SelectionCandidateStateException>(() =>
            state.ApplySelectionDecision(decision, policyPrompt: null));

        Assert.Equal(SelectionDialogPhase.Listening, state.Phase);
        Assert.Same(visibleBefore, state.VisibleCandidates);
        Assert.Null(state.SelectedCandidate);
        Assert.Null(state.SelectedResolutionKind);
        Assert.Null(state.CompletionReason);
    }

    [Fact]
    public void IntentStep_UnknownCompletionReasonFailsAtConstruction()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new SelectionDialogIntentStep<TestSelection>(
                SelectionDialogPhase.Completed,
                SelectionDialogCandidateTransition<TestSelection>.ClearTerminal(),
                spokenPrompt: null,
                (SelectionDialogCompletionReason)int.MaxValue));
    }

    [Theory]
    [InlineData(SelectionDialogPhase.Completed)]
    [InlineData(SelectionDialogPhase.Launch)]
    public void TerminalState_RejectsLatePublicTransitionsWithoutReactivation(
        SelectionDialogPhase terminalPhase)
    {
        var policy = CreatePolicy();
        var state = CreateRunStateAtPhase(policy, terminalPhase);
        var candidateBefore = state.SelectedCandidate;
        var revisionBefore = state.VisibleCandidates.Revision;
        var completionBefore = state.CompletionReason;
        var candidate = state.VisibleCandidates[0];
        var proposed = new SelectionDialogIntentStep<TestSelection>(
            SelectionDialogPhase.Launch,
            SelectionDialogCandidateTransition<TestSelection>.SelectUnique(
                candidate,
                SelectionCandidateResolutionKind.ExactName),
            spokenPrompt: null);
        var lateSelection = policy.EvaluateSelection(
            proposed,
            AcceptThreshold,
            state.CreateTurnSnapshot());
        var lateCaptureFailure = new SelectionCaptureFailureTransitionDecision(
            SelectionCaptureFailureTransitionKind.Retry,
            ExpectedCurrentCount: state.RecoverableFailureCount);

        Assert.Throws<SelectionCandidateStateException>(() =>
            state.ApplySelectionDecision(lateSelection, policyPrompt: null));
        Assert.Throws<SelectionCandidateStateException>(() =>
            state.ApplyCaptureFailureDecision(lateCaptureFailure));
        Assert.Throws<SelectionCandidateStateException>(state.CompleteAnnouncement);
        Assert.Throws<SelectionCandidateStateException>(state.ReturnToAnnouncement);

        Assert.Equal(terminalPhase, state.Phase);
        Assert.Same(candidateBefore, state.SelectedCandidate);
        Assert.Equal(revisionBefore, state.VisibleCandidates.Revision);
        Assert.Equal(completionBefore, state.CompletionReason);
    }
}
