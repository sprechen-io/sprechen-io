namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class SelectionRuntimeOwnerClosureFixture
{
    internal static SelectionCandidateMatcher<string> CreateStringMatcher()
        => new(
            static item => item,
            static item => item,
            static value => value.Trim().ToLowerInvariant().Replace(" ", string.Empty, StringComparison.Ordinal));

    internal static SelectionDialogTurnSnapshot<TSelection> CreateTurnSnapshot<TSelection>(
        SelectionCandidateSnapshot<TSelection> snapshot)
        where TSelection : class
        => new(
            snapshot,
            snapshot,
            activeAmbiguity: null,
            selectedCandidate: null,
            selectedResolutionKind: null);
}
