namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class SelectionCandidateMatcherAssertions
{
    internal static void AssertSingleMatch(
        SelectionCandidateMatch<Tuple<string, string>> match,
        SelectionCandidateMatchKind expectedKind)
    {
        Assert.Equal(expectedKind, match.Kind);
        Assert.Single(match.Candidates);
    }

    internal static void AssertNoMatch(SelectionCandidateMatch<Tuple<string, string>> match)
    {
        Assert.Equal(SelectionCandidateMatchKind.None, match.Kind);
        Assert.Empty(match.Candidates);
    }

    internal static void AssertMatchAtFirstAndThirdPositions(
        SelectionCandidateMatch<Tuple<string, string>> match,
        SelectionCandidateMatchKind expectedKind,
        string[] expectedIdentifiers)
    {
        Assert.Equal(expectedKind, match.Kind);
        Assert.Equal(expectedIdentifiers, match.Candidates.Select(candidate => candidate.Identifier));
        Assert.Equal([1, 3], match.Candidates.Select(candidate => candidate.StableNumber));
    }
}
