using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.SelectionDialogRunStateFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(SelectionConfirmationTransitionPolicyTests))]
public sealed class SelectionConfirmationTransitionBudgetTests
{
    [Fact]
    public void SessionRepairBudget_EndsExactlyAtTwoAcrossFreshCandidates()
    {
        var policy = CreatePolicy();
        var state = CreateRunStateAtStage(policy, SelectionConfirmationCaptureStage.ExplicitAuthorization);

        ApplyLowConfidenceConfirmation(state, policy);

        Assert.Equal(SelectionDialogPhase.Listening, state.Phase);
        Assert.Equal(1, state.ConfirmationRepairFailureCount);
        Assert.Null(state.SelectedCandidate);

        BeginConfirmation(state, policy, candidateIndex: 1);
        Assert.Equal(0, state.ConfirmationCaptureCount);
        Assert.Equal(1, state.ConfirmationRepairFailureCount);
        ApplyLowConfidenceConfirmation(state, policy);

        ApplyLowConfidenceConfirmation(state, policy);

        Assert.Equal(SelectionDialogPhase.Completed, state.Phase);
        Assert.Equal(SelectionDialogCompletionReason.ConfirmationRepairExhausted, state.CompletionReason);
        Assert.Equal(2, state.ConfirmationRepairFailureCount);
        Assert.Null(state.SelectedCandidate);
    }

    [Fact]
    public void CaptureFailureBudget_IsConsecutiveSeparateAndTerminalAtItsExactBound()
    {
        var policy = CreatePolicy();
        var captureFailurePolicy = new SelectionCaptureFailureTransitionPolicy(CaptureFailureLimit);
        var state = CreateRunState();
        BeginConfirmation(state, policy, candidateIndex: 0);

        for (var expectedCount = 1; expectedCount <= CaptureFailureLimit; expectedCount++)
        {
            var decision = captureFailurePolicy.Evaluate(
                "SPEECH_CAPTURE_INTERRUPTED",
                state.RecoverableFailureCount,
                state.Phase);

            Assert.Equal(
                expectedCount == CaptureFailureLimit
                    ? SelectionCaptureFailureTransitionKind.Terminal
                    : SelectionCaptureFailureTransitionKind.Retry,
                decision.Kind);
            Assert.Equal(expectedCount - 1, decision.ExpectedCurrentCount);

            state.ApplyCaptureFailureDecision(decision);

            Assert.Equal(0, state.ConfirmationRepairFailureCount);
            Assert.Equal(
                expectedCount == CaptureFailureLimit ? 0 : expectedCount,
                state.RecoverableFailureCount);
        }

        Assert.Equal(SelectionDialogPhase.Completed, state.Phase);
        Assert.Equal(SelectionDialogCompletionReason.CaptureFaultBudgetExhausted, state.CompletionReason);
        Assert.Null(state.SelectedCandidate);
        Assert.Null(state.ConfirmationCaptureStage);
    }

    [Theory]
    [InlineData(SelectionDialogPhase.Announcing)]
    [InlineData(SelectionDialogPhase.Launch)]
    [InlineData(SelectionDialogPhase.Completed)]
    public void CaptureFailurePolicy_RejectsOutOfSequencePhases(SelectionDialogPhase phase)
    {
        var policy = new SelectionCaptureFailureTransitionPolicy(CaptureFailureLimit);

        Assert.Throws<SelectionCandidateStateException>(() =>
            policy.Evaluate("SPEECH_CAPTURE_INTERRUPTED", 0, phase));
    }

    [Fact]
    public void CaptureFailurePolicy_AcceptsListeningBeforeCandidateSelection()
    {
        var policy = new SelectionCaptureFailureTransitionPolicy(CaptureFailureLimit);
        var state = CreateRunState();

        var decision = policy.Evaluate(
            "SPEECH_CAPTURE_INTERRUPTED",
            state.RecoverableFailureCount,
            state.Phase);

        Assert.Equal(SelectionCaptureFailureTransitionKind.Retry, decision.Kind);
        Assert.Equal(0, decision.ExpectedCurrentCount);
    }
}
