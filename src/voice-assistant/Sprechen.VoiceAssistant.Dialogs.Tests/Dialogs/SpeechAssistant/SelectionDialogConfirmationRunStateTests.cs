using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.SelectionDialogRunStateFixture;
using TestSelection = System.Tuple<string, string>;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

public sealed class SelectionDialogConfirmationRunStateTests
{
    [Fact]
    public void FreshCandidate_ResetsCandidateLocalStateButPreservesSessionRepairBudget()
    {
        var policy = CreatePolicy();
        var state = CreateRunState();
        BeginConfirmation(state, policy, candidateIndex: 0);
        ApplyRecognized(state, policy, Intent(SelectionDialogCommonIntent.ConfirmYes), ConfirmThreshold - 1);

        Assert.Equal(SelectionConfirmationCaptureStage.ExplicitAuthorization, state.ConfirmationCaptureStage);
        Assert.Equal(1, state.ConfirmationCaptureCount);

        ApplyRecognized(state, policy, Intent(SelectionDialogCommonIntent.ConfirmYes), ConfirmThreshold - 1);

        Assert.Equal(SelectionDialogPhase.Listening, state.Phase);
        Assert.Equal(1, state.ConfirmationRepairFailureCount);
        Assert.Null(state.SelectedCandidate);
        Assert.Null(state.ConfirmationCaptureStage);
        Assert.Equal(0, state.ConfirmationCaptureCount);
        Assert.Null(state.ActiveConfirmationPrompt);

        var nextRevision = state.VisibleCandidates.Revision;
        BeginConfirmation(state, policy, candidateIndex: 1);

        Assert.Equal(SelectionDialogPhase.Confirming, state.Phase);
        Assert.Equal(nextRevision, state.SelectedCandidate?.Revision);
        Assert.Equal(SelectionConfirmationCaptureStage.Initial, state.ConfirmationCaptureStage);
        Assert.Equal(0, state.ConfirmationCaptureCount);
        Assert.Equal(0, state.RecoverableFailureCount);
        Assert.Equal(1, state.ConfirmationRepairFailureCount);
    }

    [Fact]
    public void ApplyConfirmationDecision_RejectsStaleCandidateAndRevisionAtomically()
    {
        var policy = CreatePolicy();
        var state = CreateRunState();
        BeginConfirmation(state, policy, candidateIndex: 0);
        var staleCandidate = state.SelectedCandidate;
        var staleRevision = state.VisibleCandidates.Revision;
        var staleLaunch = policy.EvaluateRecognized(
            Intent(SelectionDialogCommonIntent.ConfirmYes),
            AcceptThreshold,
            state.CreateConfirmationStateSnapshot());
        ApplyRecognized(state, policy, Intent(SelectionDialogCommonIntent.ConfirmNo), confidencePercent: null);
        BeginConfirmation(state, policy, candidateIndex: 0);
        ApplyCaptureFailure(state);
        var currentCandidate = state.SelectedCandidate;
        var currentRevision = state.VisibleCandidates.Revision;

        Assert.NotSame(staleCandidate, currentCandidate);
        Assert.NotEqual(staleRevision, currentRevision);
        Assert.Throws<SelectionCandidateStateException>(() =>
            state.ApplyConfirmationDecision(staleLaunch, spokenPrompt: null));

        Assert.Equal(SelectionDialogPhase.Confirming, state.Phase);
        Assert.Same(currentCandidate, state.SelectedCandidate);
        Assert.Equal(currentRevision, state.VisibleCandidates.Revision);
        Assert.Equal(SelectionConfirmationCaptureStage.Initial, state.ConfirmationCaptureStage);
        Assert.Equal(0, state.ConfirmationCaptureCount);
        Assert.Equal(1, state.RecoverableFailureCount);
        Assert.Equal(0, state.ConfirmationRepairFailureCount);
    }

    [Fact]
    public void ApplyConfirmationDecision_RejectsForeignCandidateAtomically()
    {
        var policy = CreatePolicy();
        var state = CreateRunState();
        BeginConfirmation(state, policy, candidateIndex: 0);
        ApplyCaptureFailure(state);
        var selected = state.SelectedCandidate;
        var revision = state.VisibleCandidates.Revision;
        var foreign = SelectionCandidate<TestSelection>.Create(
            Item("foreign", "Foreign"),
            "foreign",
            "Foreign",
            stableNumber: 99,
            revision);
        var invalidDecision = new SelectionConfirmationTransitionDecision<TestSelection>(
            SelectionConfirmationTransitionKind.Launch,
            ProposedStep: null,
            foreign,
            revision,
            SelectionConfirmationCaptureStage.Initial,
            PromptKind: null,
            ConsumesRepairFailure: false,
            ResetsRecoverableFailure: true);

        Assert.Throws<SelectionCandidateStateException>(() =>
            state.ApplyConfirmationDecision(invalidDecision, spokenPrompt: null));

        Assert.Equal(SelectionDialogPhase.Confirming, state.Phase);
        Assert.Same(selected, state.SelectedCandidate);
        Assert.Equal(SelectionConfirmationCaptureStage.Initial, state.ConfirmationCaptureStage);
        Assert.Equal(0, state.ConfirmationCaptureCount);
        Assert.Equal(1, state.RecoverableFailureCount);
        Assert.Equal(0, state.ConfirmationRepairFailureCount);
    }

    [Fact]
    public void ApplyConfirmationDecision_RejectsDecisionFromStaleStageAtomically()
    {
        var policy = CreatePolicy();
        var state = CreateRunState();
        BeginConfirmation(state, policy, candidateIndex: 0);
        var staleLaunch = policy.EvaluateRecognized(
            Intent(SelectionDialogCommonIntent.ConfirmYes),
            AcceptThreshold,
            state.CreateConfirmationStateSnapshot());
        ApplyRecognized(state, policy, Intent(SelectionDialogCommonIntent.ConfirmYes), ConfirmThreshold - 1);
        ApplyCaptureFailure(state);
        var selected = state.SelectedCandidate;
        var activePrompt = state.ActiveConfirmationPrompt;

        Assert.Throws<SelectionCandidateStateException>(() =>
            state.ApplyConfirmationDecision(staleLaunch, spokenPrompt: null));

        Assert.Equal(SelectionDialogPhase.Confirming, state.Phase);
        Assert.Same(selected, state.SelectedCandidate);
        Assert.Equal(SelectionConfirmationCaptureStage.ExplicitAuthorization, state.ConfirmationCaptureStage);
        Assert.Equal(1, state.ConfirmationCaptureCount);
        Assert.Equal(1, state.RecoverableFailureCount);
        Assert.Equal(0, state.ConfirmationRepairFailureCount);
        Assert.Same(activePrompt, state.ActiveConfirmationPrompt);
    }

    [Theory]
    [InlineData(SelectionDialogPhase.Announcing)]
    [InlineData(SelectionDialogPhase.Listening)]
    [InlineData(SelectionDialogPhase.Launch)]
    [InlineData(SelectionDialogPhase.Completed)]
    public void ApplyConfirmationDecision_RejectsEverySkippedOrTerminalPhaseAtomically(
        SelectionDialogPhase unsupportedPhase)
    {
        var policy = CreatePolicy();
        var decisionState = CreateRunState();
        BeginConfirmation(decisionState, policy, candidateIndex: 0);
        var decision = policy.EvaluateRecognized(
            Intent(SelectionDialogCommonIntent.ConfirmYes),
            AcceptThreshold,
            decisionState.CreateConfirmationStateSnapshot());
        var state = CreateRunStateAtPhase(policy, unsupportedPhase);
        var phaseBefore = state.Phase;
        var visibleBefore = state.VisibleCandidates;
        var ambiguityBefore = state.ActiveAmbiguity;
        var selectedBefore = state.SelectedCandidate;
        var stageBefore = state.ConfirmationCaptureStage;
        var captureCountBefore = state.ConfirmationCaptureCount;
        var repairCountBefore = state.ConfirmationRepairFailureCount;
        var recoverableCountBefore = state.RecoverableFailureCount;
        var promptBefore = state.ActiveConfirmationPrompt;
        var completionBefore = state.CompletionReason;

        Assert.Throws<SelectionCandidateStateException>(() =>
            state.ApplyConfirmationDecision(decision, spokenPrompt: null));

        Assert.Equal(phaseBefore, state.Phase);
        Assert.Same(visibleBefore, state.VisibleCandidates);
        Assert.Same(ambiguityBefore, state.ActiveAmbiguity);
        Assert.Same(selectedBefore, state.SelectedCandidate);
        Assert.Equal(stageBefore, state.ConfirmationCaptureStage);
        Assert.Equal(captureCountBefore, state.ConfirmationCaptureCount);
        Assert.Equal(repairCountBefore, state.ConfirmationRepairFailureCount);
        Assert.Equal(recoverableCountBefore, state.RecoverableFailureCount);
        Assert.Same(promptBefore, state.ActiveConfirmationPrompt);
        Assert.Equal(completionBefore, state.CompletionReason);
    }

    [Fact]
    public void Completion_ClearsAllCandidateLocalAuthorityBeforeBecomingTerminal()
    {
        var policy = CreatePolicy();
        var state = CreateRunState();
        BeginConfirmation(state, policy, candidateIndex: 0);
        ApplyRecognized(state, policy, Intent(SelectionDialogCommonIntent.ConfirmYes), ConfirmThreshold - 1);
        ApplyCaptureFailure(state);

        ApplyRecognized(state, policy, Intent(SelectionDialogCommonIntent.Cancel), confidencePercent: null);

        Assert.True(state.IsTerminal);
        Assert.Equal(SelectionDialogPhase.Completed, state.Phase);
        Assert.Equal(SelectionDialogCompletionReason.UserCancelled, state.CompletionReason);
        Assert.Null(state.ActiveAmbiguity);
        Assert.Null(state.SelectedCandidate);
        Assert.Null(state.SelectedResolutionKind);
        Assert.Null(state.ConfirmationCaptureStage);
        Assert.Equal(0, state.ConfirmationCaptureCount);
        Assert.Equal(0, state.RecoverableFailureCount);
        Assert.Null(state.ActiveConfirmationPrompt);
    }

    [Theory]
    [InlineData(SelectionConfirmationCaptureStage.ExplicitAuthorization, SelectionDialogCommonIntent.ConfirmNo)]
    [InlineData(SelectionConfirmationCaptureStage.ExplicitAuthorization, SelectionDialogCommonIntent.Cancel)]
    [InlineData(SelectionConfirmationCaptureStage.ConfidenceFaultRetry, SelectionDialogCommonIntent.ConfirmNo)]
    [InlineData(SelectionConfirmationCaptureStage.ConfidenceFaultRetry, SelectionDialogCommonIntent.Cancel)]
    public void NegativeAndCancel_AreImmediateAndBudgetNeutralInBothRepairStages(
        SelectionConfirmationCaptureStage stage,
        SelectionDialogCommonIntent intent)
    {
        var policy = CreatePolicy();
        var state = CreateRunStateAtStage(policy, stage);
        var repairCount = state.ConfirmationRepairFailureCount;

        ApplyRecognized(state, policy, Intent(intent), confidencePercent: null);

        Assert.Equal(repairCount, state.ConfirmationRepairFailureCount);
        Assert.Null(state.SelectedCandidate);
        Assert.Null(state.ConfirmationCaptureStage);
        if (intent == SelectionDialogCommonIntent.Cancel)
        {
            Assert.Equal(SelectionDialogPhase.Completed, state.Phase);
            Assert.Equal(SelectionDialogCompletionReason.UserCancelled, state.CompletionReason);
        }
        else
        {
            Assert.Equal(SelectionDialogPhase.Listening, state.Phase);
            Assert.Null(state.CompletionReason);
        }
    }

    [Fact]
    public void ControlsAndSilence_KeepStageAndRepairBudgetsNeutralAcrossAllStages()
    {
        foreach (var stage in Enum.GetValues<SelectionConfirmationCaptureStage>())
        {
            var policy = CreatePolicy();
            var state = CreateRunStateAtStage(policy, stage);
            ApplyCaptureFailure(state);
            var selected = state.SelectedCandidate;
            var captureCount = state.ConfirmationCaptureCount;
            var repairCount = state.ConfirmationRepairFailureCount;
            var activePrompt = state.ActiveConfirmationPrompt;

            var silence = policy.EvaluateSilence(state.CreateConfirmationStateSnapshot());
            state.ApplyConfirmationDecision(silence, PromptFor(silence));

            Assert.Equal(stage, state.ConfirmationCaptureStage);
            Assert.Equal(captureCount, state.ConfirmationCaptureCount);
            Assert.Equal(repairCount, state.ConfirmationRepairFailureCount);
            Assert.Equal(1, state.RecoverableFailureCount);
            Assert.Same(selected, state.SelectedCandidate);
            Assert.Same(activePrompt, state.ActiveConfirmationPrompt);

            foreach (var intent in new[]
                     {
                         SelectionDialogCommonIntent.Help,
                         SelectionDialogCommonIntent.Repeat,
                         SelectionDialogCommonIntent.List
                     })
            {
                ApplyRecognized(state, policy, Intent(intent), confidencePercent: null);

                Assert.Equal(SelectionDialogPhase.Confirming, state.Phase);
                Assert.Equal(stage, state.ConfirmationCaptureStage);
                Assert.Equal(captureCount, state.ConfirmationCaptureCount);
                Assert.Equal(repairCount, state.ConfirmationRepairFailureCount);
                Assert.Equal(0, state.RecoverableFailureCount);
                Assert.Same(selected, state.SelectedCandidate);
                Assert.Same(activePrompt, state.ActiveConfirmationPrompt);
            }
        }
    }
}
