using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.SelectionCandidateMatcherTestData;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(SelectionCandidateMatcherTests))]
public sealed class SelectionCandidateMatcherTests
{
    [Fact]
    public void Matcher_Match_ExactTier_PrecedesPartialAndIdentifierTiers()
    {
        var snapshot = Matcher().CreateSnapshot(
            [
                Item("partial", "Alpha Extended"),
                Item("alpha-identifier", "Other"),
                Item("exact", "Alpha")
            ],
            SelectionRevision.Initial);

        var match = Matcher().Match(snapshot, "alpha");

        Assert.Equal(SelectionCandidateMatchKind.Exact, match.Kind);
        Assert.Single(match.Candidates);
        Assert.Equal("exact", match.Candidates[0].Identifier);
    }

    [Theory]
    [InlineData("alpha", "Alpha Extended")]
    [InlineData("alpha extended", "Alpha")]
    public void Matcher_Match_DisplayNameContainment_IsBidirectionalPartial(
        string target,
        string displayName)
    {
        var snapshot = Matcher().CreateSnapshot(
            [Item("candidate", displayName)],
            SelectionRevision.Initial);

        var match = Matcher().Match(snapshot, target);

        Assert.Equal(SelectionCandidateMatchKind.Partial, match.Kind);
        Assert.Single(match.Candidates);
    }

    [Fact]
    public void Matcher_Match_PartialTier_PrecedesIdentifierTier()
    {
        var snapshot = Matcher().CreateSnapshot(
            [
                Item("identifier-alpha", "Other"),
                Item("partial", "Alpha Extended")
            ],
            SelectionRevision.Initial);

        var match = Matcher().Match(snapshot, "alpha");

        Assert.Equal(SelectionCandidateMatchKind.Partial, match.Kind);
        Assert.Single(match.Candidates);
        Assert.Equal("partial", match.Candidates[0].Identifier);
    }

    [Fact]
    public void Matcher_Match_IdentifierContainsTarget_ReturnsEveryIdentifierCandidate()
    {
        var snapshot = Matcher().CreateSnapshot(
            [
                Item("catalog-alpha-one", "One"),
                Item("other", "Other"),
                Item("catalog-alpha-two", "Two")
            ],
            SelectionRevision.Initial);

        var match = Matcher().Match(snapshot, "alpha");

        Assert.Equal(SelectionCandidateMatchKind.Identifier, match.Kind);
        Assert.Equal(["catalog-alpha-one", "catalog-alpha-two"], match.Candidates.Select(candidate => candidate.Identifier));
        Assert.Equal([1, 3], match.Candidates.Select(candidate => candidate.StableNumber));
    }

    [Fact]
    public void Matcher_Match_NoCandidate_ReturnsNoneAtSnapshotRevision()
    {
        var revision = new SelectionRevision(7);
        var snapshot = Matcher().CreateSnapshot([Item("alpha", "Alpha")], revision);

        var match = Matcher().Match(snapshot, "gamma");

        Assert.Equal(SelectionCandidateMatchKind.None, match.Kind);
        Assert.Empty(match.Candidates);
        Assert.Same(revision, match.Revision);
    }
}
