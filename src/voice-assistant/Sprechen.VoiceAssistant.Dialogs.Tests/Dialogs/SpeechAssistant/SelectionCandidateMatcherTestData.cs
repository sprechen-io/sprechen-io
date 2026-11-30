using Sprechen.VoiceAssistant.SelectionRuntime.Dialogs.SpeechAssistant;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class SelectionCandidateMatcherTestData
{
    internal static SelectionCandidateMatcher<Tuple<string, string>> Matcher()
    {
        return new SelectionCandidateMatcher<Tuple<string, string>>(
            static item => item.Item1,
            static item => item.Item2,
            TextNormalizer.NormalizeForCompactMatching);
    }

    internal static SelectionCandidateSnapshot<Tuple<string, string>> CreateInitialSnapshot(
        IEnumerable<Tuple<string, string>> items)
        => Matcher().CreateSnapshot(items, SelectionRevision.Initial);

    internal static SelectionCandidateMatch<Tuple<string, string>> MatchInitialSnapshot(
        string target,
        IEnumerable<Tuple<string, string>> items)
    {
        var snapshot = CreateInitialSnapshot(items);
        return Matcher().Match(snapshot, target);
    }

    internal static IEnumerable<Tuple<string, string>> CreateNumberedItems(int count, string displayNamePrefix)
        => Enumerable.Range(1, count)
            .Select(number => Item($"id-{number}", $"{displayNamePrefix} {number}"));

    internal static Tuple<string, string> Item(string identifier, string displayName)
    {
        return Tuple.Create(identifier, displayName);
    }

    internal static SelectionCandidate<Tuple<string, string>> Candidate(
        string identifier,
        string displayName,
        int stableNumber,
        SelectionRevision revision)
    {
        return SelectionCandidate<Tuple<string, string>>.Create(
            Item(identifier, displayName),
            identifier,
            displayName,
            stableNumber,
            revision);
    }
}
