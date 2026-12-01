using TestSelection = System.Tuple<string, string>;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class SelectionConfirmationTransitionTestData
{
    internal const int AcceptThreshold = 80;
    internal const int ConfirmThreshold = 50;

    internal static SelectionConfirmationTransitionPolicy<TestSelection> CreatePolicy()
        => new(CreateMatcher(), AcceptThreshold, ConfirmThreshold);

    internal static SelectionCandidateMatcher<TestSelection> CreateMatcher()
        => new(
            static item => item.Item1,
            static item => item.Item2,
            static value => new string(value.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray()));

    internal static SelectionCandidateSnapshot<TestSelection> CreateSnapshot(params TestSelection[]? items)
        => CreateMatcher().CreateSnapshot(
            items is { Length: > 0 }
                ? items
                : [Item("alpha", "Alpha"), Item("beta", "Beta")],
            SelectionRevision.Initial);

    internal static SelectionConfirmationStateSnapshot<TestSelection> CreateConfirmationState(
        SelectionConfirmationCaptureStage stage,
        int repairFailureCount = 0,
        int recoverableFailureCount = 0,
        SelectionCandidateSnapshot<TestSelection>? snapshot = null)
    {
        snapshot ??= CreateSnapshot();
        var selected = snapshot[0];
        var turn = new SelectionDialogTurnSnapshot<TestSelection>(
            snapshot,
            snapshot,
            activeAmbiguity: null,
            selected,
            SelectionCandidateResolutionKind.ExactName);
        return new SelectionConfirmationStateSnapshot<TestSelection>(
            SelectionDialogPhase.Confirming,
            turn,
            stage,
            stage == SelectionConfirmationCaptureStage.Initial ? 0 : 1,
            repairFailureCount,
            recoverableFailureCount,
            Prompt());
    }

    internal static SelectionDialogIntentStep<TestSelection> CreateSelectionStep(
        SelectionCandidate<TestSelection> candidate,
        SelectionCandidateResolutionKind resolutionKind,
        SelectionDialogPhase phase = SelectionDialogPhase.Launch)
        => new(
            phase,
            SelectionDialogCandidateTransition<TestSelection>.SelectUnique(candidate, resolutionKind),
            spokenPrompt: null);

    internal static SelectionDialogCommonIntentParseResult Intent(
        SelectionDialogCommonIntent intent,
        string? targetName = null,
        int? number = null,
        bool hasCompetingIntentEvidence = false)
        => new(intent, targetName, number, hasCompetingIntentEvidence);

    internal static SelectionDialogPrompt Prompt()
        => SelectionDialogPrompt.FromText("Modeled prompt.");

    internal static TestSelection Item(string identifier, string displayName)
        => Tuple.Create(identifier, displayName);
}
