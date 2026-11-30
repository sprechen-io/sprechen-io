using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.SelectionCandidateMatcherTestData;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(SelectionCandidateMatcherTests))]
public sealed class SelectionCandidateMatcherAmbiguityTests
{
    [Fact]
    public void Matcher_Match_DuplicateExactDisplayNames_PreservesEveryCandidate()
    {
        var snapshot = Matcher().CreateSnapshot(
            [
                Item("alpha-one", "Alpha"),
                Item("beta", "Beta"),
                Item("alpha-two", "Alpha")
            ],
            SelectionRevision.Initial);

        var match = Matcher().Match(snapshot, "alpha");

        Assert.Equal(SelectionCandidateMatchKind.Exact, match.Kind);
        Assert.Equal(["alpha-one", "alpha-two"], match.Candidates.Select(candidate => candidate.Identifier));
        Assert.Equal([1, 3], match.Candidates.Select(candidate => candidate.StableNumber));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(5)]
    public void Matcher_Match_PreservesAllPartialCandidates_ForZeroOneAndMany(int count)
    {
        var snapshot = Matcher().CreateSnapshot(
            Enumerable.Range(1, count)
                .Select(number => Item($"id-{number}", $"Group {number}")),
            SelectionRevision.Initial);

        var match = Matcher().Match(snapshot, "group");

        Assert.Equal(
            count == 0 ? SelectionCandidateMatchKind.None : SelectionCandidateMatchKind.Partial,
            match.Kind);
        Assert.Equal(count, match.Candidates.Length);
        Assert.Equal(
            Enumerable.Range(1, count),
            match.Candidates.Select(candidate => candidate.StableNumber));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void Matcher_Refine_WithoutEstablishedAmbiguity_Throws(int count)
    {
        var snapshot = Matcher().CreateSnapshot(
            Enumerable.Range(1, count)
                .Select(number => Item($"id-{number}", $"Item {number}")),
            SelectionRevision.Initial);

        Assert.Throws<ArgumentException>(() => Matcher().Refine(snapshot, "item"));
    }

    [Fact]
    public void Matcher_Refine_PreservesRetainedRevisionOrderAndGappedSourceNumbers()
    {
        var revision = new SelectionRevision(4);
        var initial = Matcher().CreateSnapshot(
            [
                Item("one", "Other One"),
                Item("two", "Alpha One"),
                Item("three", "Other Three"),
                Item("four", "Alpha Two"),
                Item("five", "Gamma")
            ],
            revision);
        var active = initial.Retain([initial[4], initial[3], initial[1]]);

        var match = Matcher().Refine(active, "alpha");

        Assert.Equal(SelectionCandidateMatchKind.Partial, match.Kind);
        Assert.Same(revision, match.Revision);
        Assert.Equal([2, 4], match.Candidates.Select(candidate => candidate.StableNumber));
        Assert.Same(initial[1], match.Candidates[0]);
        Assert.Same(initial[3], match.Candidates[1]);
    }
}
