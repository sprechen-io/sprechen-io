using TestSelection = System.Tuple<string, string>;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.SelectionConfirmationTransitionTestData;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(SelectionConfirmationTransitionPolicyTests))]
public sealed class SelectionConfirmationTransitionInputTests
{
    [Fact]
    public void EvaluateRecognized_RejectsMalformedParserPayloadsBeforeApplyingConfirmationSemantics()
    {
        var policy = CreatePolicy();
        var state = CreateConfirmationState(SelectionConfirmationCaptureStage.ExplicitAuthorization);
        var malformedInputs = new[]
        {
            Intent(SelectionDialogCommonIntent.OpenCandidate),
            Intent(SelectionDialogCommonIntent.OpenCandidate, "Alpha", 1),
            Intent(SelectionDialogCommonIntent.SelectByName),
            Intent(SelectionDialogCommonIntent.SelectByName, "Alpha", 1),
            Intent(SelectionDialogCommonIntent.SelectByNumber),
            Intent(SelectionDialogCommonIntent.SelectByNumber, "Alpha", 1),
            Intent(SelectionDialogCommonIntent.ConfirmYes, "Alpha"),
            Intent(SelectionDialogCommonIntent.ConfirmNo, hasCompetingIntentEvidence: true),
            Intent(
                SelectionDialogCommonIntent.OpenCandidate,
                "Alpha",
                hasCompetingIntentEvidence: true),
            Intent(SelectionDialogCommonIntent.Unknown, number: 1)
        };

        foreach (var input in malformedInputs)
        {
            Assert.Throws<SelectionCandidateStateException>(() =>
                policy.EvaluateRecognized(input, 100, state));
        }

        var unknownWithTranscript = policy.EvaluateRecognized(
            Intent(SelectionDialogCommonIntent.Unknown, "unbekannte Eingabe"),
            100,
            state);
        Assert.Equal(SelectionConfirmationTransitionKind.Reselect, unknownWithTranscript.Kind);
    }

    [Fact]
    public void ControlsAndSilence_AreStagePreservingAndBudgetNeutralInEveryStage()
    {
        var policy = CreatePolicy();

        foreach (var stage in Enum.GetValues<SelectionConfirmationCaptureStage>())
        {
            var state = CreateStateWithRecoverableFailure(stage);
            var controls = new[]
            {
                (SelectionDialogCommonIntent.ConfirmNo, SelectionConfirmationTransitionKind.Reselect, SelectionConfirmationPromptKind.NotOpenedReselect),
                (SelectionDialogCommonIntent.Cancel, SelectionConfirmationTransitionKind.Cancellation, SelectionConfirmationPromptKind.Cancellation),
                (SelectionDialogCommonIntent.Help, SelectionConfirmationTransitionKind.PreserveStage, SelectionConfirmationPromptKind.ContextualHelp),
                (SelectionDialogCommonIntent.Repeat, SelectionConfirmationTransitionKind.PreserveStage, SelectionConfirmationPromptKind.ActiveStage),
                (SelectionDialogCommonIntent.List, SelectionConfirmationTransitionKind.PreserveStage, SelectionConfirmationPromptKind.ActiveStageList)
            };

            foreach (var (intent, expectedKind, expectedPromptKind) in controls)
            {
                var decision = policy.EvaluateRecognized(Intent(intent), confidencePercent: null, state);

                AssertRecognizedControl(decision, expectedKind, expectedPromptKind, stage);
            }

            var silence = policy.EvaluateSilence(state);
            Assert.Equal(SelectionConfirmationTransitionKind.PreserveStage, silence.Kind);
            Assert.Equal(SelectionConfirmationPromptKind.NoInputReminder, silence.PromptKind);
            Assert.Equal(stage, silence.NextStage);
            Assert.False(silence.ConsumesRepairFailure);
            Assert.False(silence.ResetsRecoverableFailure);
        }
    }

    [Theory]
    [InlineData(SelectionDialogCommonIntent.ConfirmNo, 0, (int)SelectionConfirmationTransitionKind.Reselect, SelectionConfirmationPromptKind.NotOpenedReselect)]
    [InlineData(SelectionDialogCommonIntent.ConfirmNo, 64, (int)SelectionConfirmationTransitionKind.Reselect, SelectionConfirmationPromptKind.NotOpenedReselect)]
    [InlineData(SelectionDialogCommonIntent.ConfirmNo, 84, (int)SelectionConfirmationTransitionKind.Reselect, SelectionConfirmationPromptKind.NotOpenedReselect)]
    [InlineData(SelectionDialogCommonIntent.ConfirmNo, 100, (int)SelectionConfirmationTransitionKind.Reselect, SelectionConfirmationPromptKind.NotOpenedReselect)]
    [InlineData(SelectionDialogCommonIntent.Cancel, 0, (int)SelectionConfirmationTransitionKind.Cancellation, SelectionConfirmationPromptKind.Cancellation)]
    [InlineData(SelectionDialogCommonIntent.Cancel, 64, (int)SelectionConfirmationTransitionKind.Cancellation, SelectionConfirmationPromptKind.Cancellation)]
    [InlineData(SelectionDialogCommonIntent.Cancel, 84, (int)SelectionConfirmationTransitionKind.Cancellation, SelectionConfirmationPromptKind.Cancellation)]
    [InlineData(SelectionDialogCommonIntent.Cancel, 100, (int)SelectionConfirmationTransitionKind.Cancellation, SelectionConfirmationPromptKind.Cancellation)]
    public void SafetyControls_AreConfidenceIndependentAndBudgetNeutralInEveryStage(
        SelectionDialogCommonIntent intent,
        int confidencePercent,
        int expectedKindValue,
        SelectionConfirmationPromptKind expectedPromptKind)
    {
        var expectedKind = (SelectionConfirmationTransitionKind)expectedKindValue;
        var policy = CreatePolicy();

        foreach (var stage in Enum.GetValues<SelectionConfirmationCaptureStage>())
        {
            var state = CreateStateWithRecoverableFailure(stage);

            var decision = policy.EvaluateRecognized(Intent(intent), confidencePercent, state);

            AssertRecognizedControl(decision, expectedKind, expectedPromptKind, stage);
        }
    }

    private static SelectionConfirmationStateSnapshot<TestSelection> CreateStateWithRecoverableFailure(
        SelectionConfirmationCaptureStage stage)
    {
        var repairCount = stage == SelectionConfirmationCaptureStage.ConfidenceFaultRetry ? 1 : 0;
        return CreateConfirmationState(stage, repairCount, recoverableFailureCount: 1);
    }

    private static void AssertRecognizedControl(
        SelectionConfirmationTransitionDecision<TestSelection> decision,
        SelectionConfirmationTransitionKind expectedKind,
        SelectionConfirmationPromptKind expectedPromptKind,
        SelectionConfirmationCaptureStage stage)
    {
        Assert.Equal(expectedKind, decision.Kind);
        Assert.Equal(expectedPromptKind, decision.PromptKind);
        Assert.Equal(stage, decision.NextStage);
        Assert.False(decision.ConsumesRepairFailure);
        Assert.True(decision.ResetsRecoverableFailure);
    }
}
