using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.SelectionConfirmationTransitionTestData;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(SelectionConfirmationTransitionPolicyTests))]
public sealed class SelectionConfirmationTransitionPolicyTests
{
    [Theory]
    [InlineData(SelectionDialogCommonIntent.ConfirmYes, 80, (int)SelectionConfirmationTransitionKind.Launch, null, false)]
    [InlineData(SelectionDialogCommonIntent.ConfirmYes, 79, (int)SelectionConfirmationTransitionKind.Launch, null, false)]
    [InlineData(SelectionDialogCommonIntent.ConfirmYes, 50, (int)SelectionConfirmationTransitionKind.Launch, null, false)]
    [InlineData(SelectionDialogCommonIntent.ConfirmYes, 49, (int)SelectionConfirmationTransitionKind.EnterExplicitAuthorization, SelectionConfirmationPromptKind.ExplicitAuthorization, false)]
    [InlineData(SelectionDialogCommonIntent.ConfirmYes, 0, (int)SelectionConfirmationTransitionKind.EnterExplicitAuthorization, SelectionConfirmationPromptKind.ExplicitAuthorization, false)]
    [InlineData(SelectionDialogCommonIntent.ConfirmYes, null, (int)SelectionConfirmationTransitionKind.EnterConfidenceFaultRetry, SelectionConfirmationPromptKind.VerificationUnavailable, true)]
    [InlineData(SelectionDialogCommonIntent.Unhandled, 100, (int)SelectionConfirmationTransitionKind.Reselect, SelectionConfirmationPromptKind.NotOpenedReselect, false)]
    public void EvaluateInitial_UsesBoundConfirmationThresholdAndDistinguishesMissingOrOtherInput(
        SelectionDialogCommonIntent intent,
        int? confidencePercent,
        int expectedKindValue,
        SelectionConfirmationPromptKind? expectedPromptKind,
        bool consumesRepairFailure)
    {
        var expectedKind = (SelectionConfirmationTransitionKind)expectedKindValue;
        var policy = CreatePolicy();
        var state = CreateConfirmationState(SelectionConfirmationCaptureStage.Initial);

        var decision = policy.EvaluateRecognized(Intent(intent), confidencePercent, state);

        Assert.Equal(expectedKind, decision.Kind);
        Assert.Equal(expectedPromptKind, decision.PromptKind);
        Assert.Equal(consumesRepairFailure, decision.ConsumesRepairFailure);
        Assert.Equal(
            expectedKind switch
            {
                SelectionConfirmationTransitionKind.EnterExplicitAuthorization =>
                    SelectionConfirmationCaptureStage.ExplicitAuthorization,
                SelectionConfirmationTransitionKind.EnterConfidenceFaultRetry =>
                    SelectionConfirmationCaptureStage.ConfidenceFaultRetry,
                _ => SelectionConfirmationCaptureStage.Initial
            },
            decision.NextStage);
    }

    [Theory]
    [InlineData(SelectionConfirmationCaptureStage.Initial, 0, 100, (int)SelectionConfirmationTransitionKind.Reselect)]
    [InlineData(SelectionConfirmationCaptureStage.Initial, 0, null, (int)SelectionConfirmationTransitionKind.Reselect)]
    [InlineData(SelectionConfirmationCaptureStage.ExplicitAuthorization, 0, 100, (int)SelectionConfirmationTransitionKind.Reselect)]
    [InlineData(SelectionConfirmationCaptureStage.ExplicitAuthorization, 0, null, (int)SelectionConfirmationTransitionKind.Reselect)]
    [InlineData(SelectionConfirmationCaptureStage.ConfidenceFaultRetry, 1, 100, (int)SelectionConfirmationTransitionKind.RepairExhaustedTerminal)]
    [InlineData(SelectionConfirmationCaptureStage.ConfidenceFaultRetry, 1, null, (int)SelectionConfirmationTransitionKind.RepairExhaustedTerminal)]
    public void EvaluateRecognized_ConflictedConfirmYesNeverGrantsLaunchAuthority(
        SelectionConfirmationCaptureStage stage,
        int repairFailureCount,
        int? confidencePercent,
        int expectedKindValue)
    {
        var policy = CreatePolicy();
        var state = CreateConfirmationState(stage, repairFailureCount);

        var decision = policy.EvaluateRecognized(
            Intent(
                SelectionDialogCommonIntent.ConfirmYes,
                hasCompetingIntentEvidence: true),
            confidencePercent,
            state);

        Assert.Equal((SelectionConfirmationTransitionKind)expectedKindValue, decision.Kind);
        Assert.NotEqual(SelectionConfirmationTransitionKind.VerificationFailedTerminal, decision.Kind);
        Assert.Same(state.Turn.SelectedCandidate, decision.ExpectedCandidate);
    }

    [Theory]
    [InlineData(SelectionDialogCommonIntent.ConfirmYes, 80, (int)SelectionConfirmationTransitionKind.Launch, null)]
    [InlineData(SelectionDialogCommonIntent.ConfirmYes, 50, (int)SelectionConfirmationTransitionKind.Launch, null)]
    [InlineData(SelectionDialogCommonIntent.ConfirmYes, 49, (int)SelectionConfirmationTransitionKind.RepairExhaustedTerminal, SelectionConfirmationPromptKind.RepairExhaustedTerminal)]
    [InlineData(SelectionDialogCommonIntent.ConfirmYes, null, (int)SelectionConfirmationTransitionKind.VerificationFailedTerminal, SelectionConfirmationPromptKind.VerificationFailedTerminal)]
    [InlineData(SelectionDialogCommonIntent.OpenCandidate, 50, (int)SelectionConfirmationTransitionKind.Launch, null)]
    [InlineData(SelectionDialogCommonIntent.OpenCandidate, 49, (int)SelectionConfirmationTransitionKind.RepairExhaustedTerminal, SelectionConfirmationPromptKind.RepairExhaustedTerminal)]
    [InlineData(SelectionDialogCommonIntent.OpenCandidate, null, (int)SelectionConfirmationTransitionKind.VerificationFailedTerminal, SelectionConfirmationPromptKind.VerificationFailedTerminal)]
    [InlineData(SelectionDialogCommonIntent.SelectByNumber, 100, (int)SelectionConfirmationTransitionKind.Launch, null)]
    [InlineData(SelectionDialogCommonIntent.SelectByNumber, 0, (int)SelectionConfirmationTransitionKind.RepairExhaustedTerminal, SelectionConfirmationPromptKind.RepairExhaustedTerminal)]
    [InlineData(SelectionDialogCommonIntent.SelectByNumber, null, (int)SelectionConfirmationTransitionKind.VerificationFailedTerminal, SelectionConfirmationPromptKind.VerificationFailedTerminal)]
    public void EvaluateConfidenceFaultRetry_AllowsBoundYesOrExactCandidateAuthorizationAtConfirmThreshold(
        SelectionDialogCommonIntent intent,
        int? confidencePercent,
        int expectedKindValue,
        SelectionConfirmationPromptKind? expectedPromptKind)
    {
        var expectedKind = (SelectionConfirmationTransitionKind)expectedKindValue;
        var policy = CreatePolicy();
        var state = CreateConfirmationState(
            SelectionConfirmationCaptureStage.ConfidenceFaultRetry,
            repairFailureCount: 1);
        var selected = state.Turn.SelectedCandidate!;
        var input = intent switch
        {
            SelectionDialogCommonIntent.OpenCandidate => Intent(intent, selected.DisplayName),
            SelectionDialogCommonIntent.SelectByNumber => Intent(intent, number: selected.StableNumber),
            _ => Intent(intent)
        };

        var decision = policy.EvaluateRecognized(input, confidencePercent, state);

        Assert.Equal(expectedKind, decision.Kind);
        Assert.Equal(expectedPromptKind, decision.PromptKind);
        Assert.Equal(expectedKind != SelectionConfirmationTransitionKind.Launch, decision.ConsumesRepairFailure);
        Assert.True(decision.ResetsRecoverableFailure);
        Assert.Equal(SelectionConfirmationCaptureStage.ConfidenceFaultRetry, decision.NextStage);
        Assert.Null(decision.ProposedStep);
        Assert.Same(selected, decision.ExpectedCandidate);
        Assert.Equal(selected.Revision, decision.ExpectedRevision);
    }

    [Theory]
    [InlineData(SelectionDialogPhase.Announcing)]
    [InlineData(SelectionDialogPhase.Listening)]
    [InlineData(SelectionDialogPhase.Launch)]
    [InlineData(SelectionDialogPhase.Completed)]
    public void ConfirmationEvaluation_RejectsEverySkippedOrTerminalPhase(
        SelectionDialogPhase unsupportedPhase)
    {
        var policy = CreatePolicy();
        var invalidState = CreateConfirmationState(SelectionConfirmationCaptureStage.Initial) with
        {
            Phase = unsupportedPhase
        };

        Assert.Throws<SelectionCandidateStateException>(() =>
            policy.EvaluateRecognized(
                Intent(SelectionDialogCommonIntent.ConfirmYes),
                AcceptThreshold,
                invalidState));
        Assert.Throws<SelectionCandidateStateException>(() =>
            policy.EvaluateSilence(invalidState));
    }
}
