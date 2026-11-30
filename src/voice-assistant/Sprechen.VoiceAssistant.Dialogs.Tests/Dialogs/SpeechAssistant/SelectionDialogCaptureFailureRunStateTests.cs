using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.SelectionDialogRunStateFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

public sealed class SelectionDialogCaptureFailureRunStateTests
{
    [Fact]
    public void ApplyCaptureFailureDecision_RejectsStaleCountAtomically()
    {
        var policy = CreatePolicy();
        var state = CreateRunState();
        BeginConfirmation(state, policy, candidateIndex: 0);
        var captureFailurePolicy = new SelectionCaptureFailureTransitionPolicy(CaptureFailureLimit);
        var first = captureFailurePolicy.Evaluate(
            "SPEECH_CAPTURE_INTERRUPTED",
            state.RecoverableFailureCount,
            state.Phase);
        var stale = captureFailurePolicy.Evaluate(
            "SPEECH_CAPTURE_INTERRUPTED",
            state.RecoverableFailureCount,
            state.Phase);
        state.ApplyCaptureFailureDecision(first);

        Assert.Throws<SelectionCandidateStateException>(() => state.ApplyCaptureFailureDecision(stale));

        Assert.Equal(SelectionDialogPhase.Confirming, state.Phase);
        Assert.Equal(1, state.RecoverableFailureCount);
        Assert.Equal(0, state.ConfirmationRepairFailureCount);
        Assert.NotNull(state.SelectedCandidate);
    }

    [Theory]
    [InlineData(SelectionDialogPhase.Announcing)]
    [InlineData(SelectionDialogPhase.Completed)]
    [InlineData(SelectionDialogPhase.Launch)]
    public void ApplyCaptureFailureDecision_RejectsUnsupportedPhaseAtomically(
        SelectionDialogPhase unsupportedPhase)
    {
        var policy = CreatePolicy();
        var state = CreateRunStateAtPhase(policy, unsupportedPhase);
        var selectedBefore = state.SelectedCandidate;
        var completionBefore = state.CompletionReason;
        var decision = new SelectionCaptureFailureTransitionDecision(
            SelectionCaptureFailureTransitionKind.Retry,
            ExpectedCurrentCount: 0);

        Assert.Throws<SelectionCandidateStateException>(() =>
            state.ApplyCaptureFailureDecision(decision));

        Assert.Equal(unsupportedPhase, state.Phase);
        Assert.Equal(0, state.RecoverableFailureCount);
        Assert.Same(selectedBefore, state.SelectedCandidate);
        Assert.Equal(completionBefore, state.CompletionReason);
    }

    [Fact]
    public void ApplyCaptureFailureDecision_RejectsUnknownKindAtomically()
    {
        var state = CreateRunState();
        var decision = new SelectionCaptureFailureTransitionDecision(
            (SelectionCaptureFailureTransitionKind)int.MaxValue,
            ExpectedCurrentCount: 0);

        Assert.Throws<SelectionCandidateStateException>(() =>
            state.ApplyCaptureFailureDecision(decision));

        Assert.Equal(SelectionDialogPhase.Listening, state.Phase);
        Assert.Equal(0, state.RecoverableFailureCount);
        Assert.Null(state.CompletionReason);
    }

    [Theory]
    [InlineData(SelectionDialogPhase.Listening)]
    [InlineData(SelectionDialogPhase.Confirming)]
    public void ApplyCaptureFailureDecision_AcceptsActiveCapturePhase(
        SelectionDialogPhase activePhase)
    {
        var policy = CreatePolicy();
        var state = CreateRunStateAtPhase(policy, activePhase);
        var decision = new SelectionCaptureFailureTransitionDecision(
            SelectionCaptureFailureTransitionKind.Retry,
            ExpectedCurrentCount: 0);

        state.ApplyCaptureFailureDecision(decision);

        Assert.Equal(activePhase, state.Phase);
        Assert.Equal(1, state.RecoverableFailureCount);
    }
}
