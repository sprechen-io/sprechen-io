using TestSelection = System.Tuple<string, string>;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.SelectionConfirmationTransitionTestData;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(SelectionConfirmationTransitionPolicyTests))]
public sealed class SelectionConfirmationTransitionConfidenceTests
{
    [Fact]
    public void Constructor_RejectsInvalidThresholds()
    {
        var matcher = CreateMatcher();

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new SelectionConfirmationTransitionPolicy<TestSelection>(matcher, -1, ConfirmThreshold));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new SelectionConfirmationTransitionPolicy<TestSelection>(matcher, 101, ConfirmThreshold));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new SelectionConfirmationTransitionPolicy<TestSelection>(matcher, AcceptThreshold, -1));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new SelectionConfirmationTransitionPolicy<TestSelection>(matcher, AcceptThreshold, 101));
        Assert.Throws<ArgumentException>(() =>
            new SelectionConfirmationTransitionPolicy<TestSelection>(matcher, 49, 50));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    public void Evaluation_RejectsInvalidRecognizerConfidence(int confidencePercent)
    {
        var policy = CreatePolicy();
        var snapshot = CreateSnapshot();
        var proposed = CreateSelectionStep(snapshot[0], SelectionCandidateResolutionKind.PartialName);
        var turn = CreateListeningTurn(snapshot);
        var confirmation = CreateConfirmationState(SelectionConfirmationCaptureStage.Initial, snapshot: snapshot);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            policy.EvaluateSelection(proposed, confidencePercent, turn));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            policy.EvaluateRecognized(Intent(SelectionDialogCommonIntent.ConfirmYes), confidencePercent, confirmation));
    }

    [Theory]
    [InlineData(80, SelectionCandidateResolutionKind.PartialName, (int)SelectionConfirmationTransitionKind.PassThroughSelection, null)]
    [InlineData(79, SelectionCandidateResolutionKind.PartialName, (int)SelectionConfirmationTransitionKind.EnterInitialConfirmation, SelectionConfirmationPromptKind.InitialConfirmation)]
    [InlineData(50, SelectionCandidateResolutionKind.PartialName, (int)SelectionConfirmationTransitionKind.EnterInitialConfirmation, SelectionConfirmationPromptKind.InitialConfirmation)]
    [InlineData(49, SelectionCandidateResolutionKind.PartialName, (int)SelectionConfirmationTransitionKind.EnterInitialConfirmation, SelectionConfirmationPromptKind.LowConfidenceConfirmation)]
    [InlineData(0, SelectionCandidateResolutionKind.ExactName, (int)SelectionConfirmationTransitionKind.EnterInitialConfirmation, SelectionConfirmationPromptKind.InitialConfirmation)]
    [InlineData(null, SelectionCandidateResolutionKind.PartialName, (int)SelectionConfirmationTransitionKind.EnterInitialConfirmation, SelectionConfirmationPromptKind.InitialConfirmation)]
    public void EvaluateSelection_UsesInclusiveAcceptConfirmAndExactMatchBoundaries(
        int? confidencePercent,
        SelectionCandidateResolutionKind resolutionKind,
        int expectedKindValue,
        SelectionConfirmationPromptKind? expectedPromptKind)
    {
        var expectedKind = (SelectionConfirmationTransitionKind)expectedKindValue;
        var policy = CreatePolicy();
        var snapshot = CreateSnapshot();
        var proposed = CreateSelectionStep(snapshot[0], resolutionKind);

        var decision = policy.EvaluateSelection(proposed, confidencePercent, CreateListeningTurn(snapshot));

        Assert.Equal(expectedKind, decision.Kind);
        Assert.Equal(expectedPromptKind, decision.PromptKind);
        Assert.False(decision.ConsumesRepairFailure);
        Assert.True(decision.ResetsRecoverableFailure);
        Assert.Same(snapshot[0], decision.ExpectedCandidate);
        Assert.Equal(snapshot.Revision, decision.ExpectedRevision);
        if (expectedKind == SelectionConfirmationTransitionKind.PassThroughSelection)
        {
            Assert.Same(proposed, decision.ProposedStep);
            Assert.Null(decision.NextStage);
        }
        else
        {
            Assert.Equal(SelectionDialogPhase.Confirming, decision.ProposedStep?.NextPhase);
            Assert.Equal(SelectionConfirmationCaptureStage.Initial, decision.NextStage);
        }
    }

    [Fact]
    public void EvaluateSelection_RespectsARequiredConfirmationEvenAtHighConfidence()
    {
        var policy = CreatePolicy();
        var snapshot = CreateSnapshot();
        var proposed = CreateSelectionStep(
            snapshot[0],
            SelectionCandidateResolutionKind.ExactName,
            SelectionDialogPhase.Confirming);

        var decision = policy.EvaluateSelection(proposed, 100, CreateListeningTurn(snapshot));

        Assert.Equal(SelectionConfirmationTransitionKind.EnterInitialConfirmation, decision.Kind);
        Assert.Equal(SelectionConfirmationPromptKind.InitialConfirmation, decision.PromptKind);
    }

    private static SelectionDialogTurnSnapshot<TestSelection> CreateListeningTurn(
        SelectionCandidateSnapshot<TestSelection> snapshot)
        => new(snapshot, snapshot, activeAmbiguity: null, selectedCandidate: null, selectedResolutionKind: null);
}
