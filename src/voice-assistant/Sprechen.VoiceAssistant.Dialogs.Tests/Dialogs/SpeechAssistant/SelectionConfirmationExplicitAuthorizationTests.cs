using TestSelection = System.Tuple<string, string>;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.SelectionConfirmationTransitionTestData;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(SelectionConfirmationTransitionPolicyTests))]
public sealed class SelectionConfirmationExplicitAuthorizationTests
{
    [Theory]
    [InlineData(true, 50)]
    [InlineData(true, 100)]
    [InlineData(false, 50)]
    [InlineData(false, 100)]
    public void EvaluateExplicitAuthorization_LaunchesExactRetainedNameOrStableNumberAtOrAboveConfirmThreshold(
        bool authorizeByName,
        int confidencePercent)
    {
        var policy = CreatePolicy();
        var state = CreateConfirmationState(SelectionConfirmationCaptureStage.ExplicitAuthorization);
        var selected = state.Turn.SelectedCandidate!;
        var input = authorizeByName
            ? Intent(SelectionDialogCommonIntent.OpenCandidate, selected.DisplayName)
            : Intent(SelectionDialogCommonIntent.SelectByNumber, number: selected.StableNumber);

        var decision = policy.EvaluateRecognized(input, confidencePercent, state);

        Assert.Equal(SelectionConfirmationTransitionKind.Launch, decision.Kind);
        Assert.False(decision.ConsumesRepairFailure);
        Assert.Same(selected, decision.ExpectedCandidate);
        Assert.Equal(selected.Revision, decision.ExpectedRevision);
    }

    [Theory]
    [InlineData(50)]
    [InlineData(100)]
    public void EvaluateExplicitAuthorization_LaunchesBoundConfirmYesAtOrAboveConfirmThreshold(
        int confidencePercent)
    {
        var policy = CreatePolicy();
        var state = CreateConfirmationState(SelectionConfirmationCaptureStage.ExplicitAuthorization);

        var decision = policy.EvaluateRecognized(
            Intent(SelectionDialogCommonIntent.ConfirmYes),
            confidencePercent,
            state);

        Assert.Equal(SelectionConfirmationTransitionKind.Launch, decision.Kind);
        Assert.False(decision.ConsumesRepairFailure);
        Assert.Same(state.Turn.SelectedCandidate, decision.ExpectedCandidate);
        Assert.Equal(state.Turn.SelectedCandidate!.Revision, decision.ExpectedRevision);
    }

    [Theory]
    [InlineData(49)]
    [InlineData(0)]
    public void EvaluateExplicitAuthorization_BoundConfirmYesBelowConfirmThresholdNeverLaunches(
        int confidencePercent)
    {
        var policy = CreatePolicy();
        var state = CreateConfirmationState(SelectionConfirmationCaptureStage.ExplicitAuthorization);

        var decision = policy.EvaluateRecognized(
            Intent(SelectionDialogCommonIntent.ConfirmYes),
            confidencePercent,
            state);

        Assert.Equal(SelectionConfirmationTransitionKind.Reselect, decision.Kind);
        Assert.Equal(SelectionConfirmationPromptKind.NotOpenedReselect, decision.PromptKind);
        Assert.True(decision.ConsumesRepairFailure);
    }

    [Theory]
    [InlineData(true, 49)]
    [InlineData(true, 0)]
    [InlineData(false, 49)]
    [InlineData(false, 0)]
    public void EvaluateExplicitAuthorization_BelowConfirmThresholdNeverBecomesLaunchAuthority(
        bool authorizeByName,
        int confidencePercent)
    {
        var policy = CreatePolicy();
        var state = CreateConfirmationState(SelectionConfirmationCaptureStage.ExplicitAuthorization);
        var selected = state.Turn.SelectedCandidate!;
        var input = authorizeByName
            ? Intent(SelectionDialogCommonIntent.OpenCandidate, selected.DisplayName)
            : Intent(SelectionDialogCommonIntent.SelectByNumber, number: selected.StableNumber);

        var decision = policy.EvaluateRecognized(input, confidencePercent, state);

        Assert.Equal(SelectionConfirmationTransitionKind.Reselect, decision.Kind);
        Assert.Equal(SelectionConfirmationPromptKind.NotOpenedReselect, decision.PromptKind);
        Assert.True(decision.ConsumesRepairFailure);
    }

    [Fact]
    public void EvaluateExplicitAuthorization_WhenModeledConfirmThresholdIsZero_AllowsExactAuthorizationAtZero()
    {
        var policy = new SelectionConfirmationTransitionPolicy<TestSelection>(
            CreateMatcher(),
            AcceptThreshold,
            minimumConfidenceToConfirm: 0);
        var state = CreateConfirmationState(SelectionConfirmationCaptureStage.ExplicitAuthorization);
        var selected = state.Turn.SelectedCandidate!;

        var decision = policy.EvaluateRecognized(
            Intent(SelectionDialogCommonIntent.OpenCandidate, selected.DisplayName),
            confidencePercent: 0,
            state);

        Assert.Equal(SelectionConfirmationTransitionKind.Launch, decision.Kind);
    }

    [Fact]
    public void EvaluateExplicitAuthorization_RejectsWrongForeignDuplicateAndUntargetedCandidates()
    {
        var policy = CreatePolicy();
        var ordinaryState = CreateConfirmationState(SelectionConfirmationCaptureStage.ExplicitAuthorization);
        var duplicateSnapshot = CreateSnapshot(
            Item("alpha-one", "Shared"),
            Item("alpha-two", "Shared"));
        var duplicateState = CreateConfirmationState(
            SelectionConfirmationCaptureStage.ExplicitAuthorization,
            snapshot: duplicateSnapshot);
        var adversarial = new[]
        {
            (ordinaryState, Intent(SelectionDialogCommonIntent.OpenCandidate, "Beta")),
            (ordinaryState, Intent(SelectionDialogCommonIntent.OpenCandidate, "Foreign")),
            (ordinaryState, Intent(SelectionDialogCommonIntent.SelectByNumber, number: 2)),
            (duplicateState, Intent(SelectionDialogCommonIntent.OpenCandidate, "Shared"))
        };

        foreach (var (state, input) in adversarial)
        {
            var decision = policy.EvaluateRecognized(input, 100, state);

            Assert.Equal(SelectionConfirmationTransitionKind.Reselect, decision.Kind);
            Assert.Equal(SelectionConfirmationPromptKind.NotOpenedReselect, decision.PromptKind);
            Assert.True(decision.ConsumesRepairFailure);
        }
    }

    [Theory]
    [InlineData(SelectionDialogCommonIntent.ConfirmYes, 0, (int)SelectionConfirmationTransitionKind.Reselect, SelectionConfirmationPromptKind.NotOpenedReselect)]
    [InlineData(SelectionDialogCommonIntent.ConfirmYes, 1, (int)SelectionConfirmationTransitionKind.VerificationFailedTerminal, SelectionConfirmationPromptKind.VerificationFailedTerminal)]
    [InlineData(SelectionDialogCommonIntent.OpenCandidate, 0, (int)SelectionConfirmationTransitionKind.Reselect, SelectionConfirmationPromptKind.NotOpenedReselect)]
    [InlineData(SelectionDialogCommonIntent.OpenCandidate, 1, (int)SelectionConfirmationTransitionKind.VerificationFailedTerminal, SelectionConfirmationPromptKind.VerificationFailedTerminal)]
    public void EvaluateExplicitAuthorization_MissingConfidenceNeverBecomesLaunchAuthority(
        SelectionDialogCommonIntent intent,
        int repairFailureCount,
        int expectedKindValue,
        SelectionConfirmationPromptKind expectedPromptKind)
    {
        var expectedKind = (SelectionConfirmationTransitionKind)expectedKindValue;
        var policy = CreatePolicy();
        var state = CreateConfirmationState(
            SelectionConfirmationCaptureStage.ExplicitAuthorization,
            repairFailureCount);
        var selected = state.Turn.SelectedCandidate!;
        var input = intent == SelectionDialogCommonIntent.OpenCandidate
            ? Intent(intent, selected.DisplayName)
            : Intent(intent);

        var decision = policy.EvaluateRecognized(
            input,
            confidencePercent: null,
            state);

        Assert.Equal(expectedKind, decision.Kind);
        Assert.Equal(expectedPromptKind, decision.PromptKind);
        Assert.True(decision.ConsumesRepairFailure);
    }
}
