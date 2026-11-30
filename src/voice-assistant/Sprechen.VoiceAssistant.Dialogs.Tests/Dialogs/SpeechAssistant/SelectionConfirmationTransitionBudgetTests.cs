using TestSelection = System.Tuple<string, string>;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.SelectionConfirmationTransitionTestData;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(SelectionConfirmationTransitionPolicyTests))]
public sealed class SelectionConfirmationTransitionBudgetTests
{
    private const int CaptureFailureLimit = 3;

    [Fact]
    public void SessionRepairBudget_EndsExactlyAtTwoAcrossFreshCandidates()
    {
        var policy = CreatePolicy();
        var state = CreateRunState();
        BeginConfirmation(state, policy, candidateIndex: 0);
        EnterExplicitAuthorization(state, policy);

        ApplyRecognized(state, policy, Intent(SelectionDialogCommonIntent.ConfirmYes), ConfirmThreshold - 1);

        Assert.Equal(SelectionDialogPhase.Listening, state.Phase);
        Assert.Equal(1, state.ConfirmationRepairFailureCount);
        Assert.Null(state.SelectedCandidate);

        BeginConfirmation(state, policy, candidateIndex: 1);
        Assert.Equal(0, state.ConfirmationCaptureCount);
        Assert.Equal(1, state.ConfirmationRepairFailureCount);
        EnterExplicitAuthorization(state, policy);

        ApplyRecognized(state, policy, Intent(SelectionDialogCommonIntent.ConfirmYes), ConfirmThreshold - 1);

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

    private static SelectionDialogRunState<TestSelection> CreateRunState()
    {
        var state = new SelectionDialogRunState<TestSelection>(CreateSnapshot(), initialListeningTranscript: null);
        state.CompleteAnnouncement();
        return state;
    }

    private static void BeginConfirmation(
        SelectionDialogRunState<TestSelection> state,
        SelectionConfirmationTransitionPolicy<TestSelection> policy,
        int candidateIndex)
    {
        var candidate = state.VisibleCandidates[candidateIndex];
        var proposed = CreateSelectionStep(candidate, SelectionCandidateResolutionKind.PartialName);
        var decision = policy.EvaluateSelection(proposed, ConfirmThreshold, state.CreateTurnSnapshot());
        state.ApplySelectionDecision(decision, PromptFor(decision));
    }

    private static void EnterExplicitAuthorization(
        SelectionDialogRunState<TestSelection> state,
        SelectionConfirmationTransitionPolicy<TestSelection> policy)
        => ApplyRecognized(state, policy, Intent(SelectionDialogCommonIntent.ConfirmYes), ConfirmThreshold - 1);

    private static void ApplyRecognized(
        SelectionDialogRunState<TestSelection> state,
        SelectionConfirmationTransitionPolicy<TestSelection> policy,
        SelectionDialogCommonIntentParseResult input,
        int? confidencePercent)
    {
        var decision = policy.EvaluateRecognized(input, confidencePercent, state.CreateConfirmationStateSnapshot());
        state.ApplyConfirmationDecision(decision, PromptFor(decision));
    }

    private static SelectionDialogPrompt? PromptFor(
        SelectionConfirmationTransitionDecision<TestSelection> decision)
        => decision.PromptKind.HasValue ? Prompt() : null;
}
