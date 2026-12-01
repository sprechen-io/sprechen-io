using TestSelection = System.Tuple<string, string>;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class SelectionDialogRunStateFixture
{
    internal const int AcceptThreshold = 80;
    internal const int ConfirmThreshold = 50;
    internal const int CaptureFailureLimit = 3;

    internal static SelectionConfirmationTransitionPolicy<TestSelection> CreatePolicy()
        => new(CreateMatcher(), AcceptThreshold, ConfirmThreshold);

    private static SelectionCandidateMatcher<TestSelection> CreateMatcher()
        => new(
            static item => item.Item1,
            static item => item.Item2,
            static value => new string(value.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray()));

    internal static SelectionDialogRunState<TestSelection> CreateRunState()
    {
        var state = CreateAnnouncingRunState();
        state.CompleteAnnouncement();
        return state;
    }

    private static SelectionDialogRunState<TestSelection> CreateAnnouncingRunState()
    {
        var snapshot = CreateMatcher().CreateSnapshot(
            [Item("alpha", "Alpha"), Item("beta", "Beta")],
            SelectionRevision.Initial);
        return new SelectionDialogRunState<TestSelection>(snapshot, initialListeningTranscript: null);
    }

    internal static SelectionDialogRunState<TestSelection> CreateRunStateAtPhase(
        SelectionConfirmationTransitionPolicy<TestSelection> policy,
        SelectionDialogPhase phase)
    {
        if (phase == SelectionDialogPhase.Announcing)
        {
            return CreateAnnouncingRunState();
        }

        var state = CreateRunState();
        if (phase == SelectionDialogPhase.Listening)
        {
            return state;
        }

        if (phase == SelectionDialogPhase.Confirming)
        {
            BeginConfirmation(state, policy, candidateIndex: 0);
            return state;
        }

        if (phase == SelectionDialogPhase.Launch)
        {
            var candidate = state.VisibleCandidates[0];
            var proposed = new SelectionDialogIntentStep<TestSelection>(
                SelectionDialogPhase.Launch,
                SelectionDialogCandidateTransition<TestSelection>.SelectUnique(
                    candidate,
                    SelectionCandidateResolutionKind.ExactName),
                spokenPrompt: null);
            var decision = policy.EvaluateSelection(
                proposed,
                AcceptThreshold,
                state.CreateTurnSnapshot());
            state.ApplySelectionDecision(decision, policyPrompt: null);
            return state;
        }

        if (phase == SelectionDialogPhase.Completed)
        {
            var step = new SelectionDialogIntentStep<TestSelection>(
                SelectionDialogPhase.Completed,
                SelectionDialogCandidateTransition<TestSelection>.ClearTerminal(),
                spokenPrompt: null,
                SelectionDialogCompletionReason.UserCancelled);
            state.ApplySelectionDecision(PassThroughDecision(step), policyPrompt: null);
            return state;
        }

        throw new ArgumentOutOfRangeException(nameof(phase), phase, "Unsupported test phase.");
    }

    internal static SelectionConfirmationTransitionDecision<TestSelection> PassThroughDecision(
        SelectionDialogIntentStep<TestSelection> step)
        => new(
            SelectionConfirmationTransitionKind.PassThroughSelection,
            step,
            ExpectedCandidate: null,
            ExpectedRevision: null,
            NextStage: null,
            PromptKind: null,
            ConsumesRepairFailure: false,
            ResetsRecoverableFailure: true);

    internal static SelectionDialogRunState<TestSelection> CreateRunStateAtStage(
        SelectionConfirmationTransitionPolicy<TestSelection> policy,
        SelectionConfirmationCaptureStage stage)
    {
        var state = CreateRunState();
        BeginConfirmation(state, policy, candidateIndex: 0);
        if (stage == SelectionConfirmationCaptureStage.ExplicitAuthorization)
        {
            ApplyLowConfidenceConfirmation(state, policy);
        }
        else if (stage == SelectionConfirmationCaptureStage.ConfidenceFaultRetry)
        {
            ApplyRecognized(state, policy, Intent(SelectionDialogCommonIntent.ConfirmYes), confidencePercent: null);
        }

        return state;
    }

    internal static void ApplyLowConfidenceConfirmation(
        SelectionDialogRunState<TestSelection> state,
        SelectionConfirmationTransitionPolicy<TestSelection> policy)
        => ApplyRecognized(state, policy, Intent(SelectionDialogCommonIntent.ConfirmYes), ConfirmThreshold - 1);

    internal static void BeginConfirmation(
        SelectionDialogRunState<TestSelection> state,
        SelectionConfirmationTransitionPolicy<TestSelection> policy,
        int candidateIndex)
    {
        var candidate = state.VisibleCandidates[candidateIndex];
        var proposed = new SelectionDialogIntentStep<TestSelection>(
            SelectionDialogPhase.Launch,
            SelectionDialogCandidateTransition<TestSelection>.SelectUnique(
                candidate,
                SelectionCandidateResolutionKind.PartialName),
            spokenPrompt: null);
        var decision = policy.EvaluateSelection(proposed, ConfirmThreshold, state.CreateTurnSnapshot());
        state.ApplySelectionDecision(decision, PromptFor(decision));
    }

    internal static void ApplyRecognized(
        SelectionDialogRunState<TestSelection> state,
        SelectionConfirmationTransitionPolicy<TestSelection> policy,
        SelectionDialogCommonIntentParseResult input,
        int? confidencePercent)
    {
        var decision = policy.EvaluateRecognized(input, confidencePercent, state.CreateConfirmationStateSnapshot());
        state.ApplyConfirmationDecision(decision, PromptFor(decision));
    }

    internal static void ApplyCaptureFailure(
        SelectionDialogRunState<TestSelection> state)
    {
        var decision = new SelectionCaptureFailureTransitionPolicy(CaptureFailureLimit).Evaluate(
            "SPEECH_CAPTURE_INTERRUPTED",
            state.RecoverableFailureCount,
            state.Phase);
        state.ApplyCaptureFailureDecision(decision);
    }

    internal static SelectionDialogCommonIntentParseResult Intent(
        SelectionDialogCommonIntent intent,
        string? targetName = null,
        int? number = null)
        => new(intent, targetName, number);

    internal static SelectionDialogPrompt? PromptFor(
        SelectionConfirmationTransitionDecision<TestSelection> decision)
        => decision.PromptKind.HasValue ? Prompt() : null;

    internal static SelectionDialogPrompt Prompt()
        => SelectionDialogPrompt.FromText("Modeled prompt.");

    internal static TestSelection Item(string identifier, string displayName)
        => Tuple.Create(identifier, displayName);
}
