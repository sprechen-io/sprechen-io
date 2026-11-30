using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.SelectionCandidateMatcherAssertions;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.SelectionCandidateMatcherTestData;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(SelectionCandidateMatcherTests))]
public sealed class SelectionCandidateMatcherTests
{
    [Fact]
    public void Matcher_Match_ExactTier_PrecedesPartialAndIdentifierTiers()
    {
        var match = MatchInitialSnapshot("alpha",
            [
                Item("partial", "Alpha Extended"),
                Item("alpha-identifier", "Other"),
                Item("exact", "Alpha")
            ]);

        AssertSingleMatch(match, SelectionCandidateMatchKind.Exact);
        Assert.Equal("exact", match.Candidates[0].Identifier);
    }

    [Theory]
    [InlineData("alpha", "Alpha Extended")]
    [InlineData("alpha extended", "Alpha")]
    public void Matcher_Match_DisplayNameContainment_IsBidirectionalPartial(
        string target,
        string displayName)
    {
        var match = MatchInitialSnapshot(target, [Item("candidate", displayName)]);

        AssertSingleMatch(match, SelectionCandidateMatchKind.Partial);
    }

    [Fact]
    public void Matcher_Match_PartialTier_PrecedesIdentifierTier()
    {
        var match = MatchInitialSnapshot("alpha",
            [
                Item("identifier-alpha", "Other"),
                Item("partial", "Alpha Extended")
            ]);

        AssertSingleMatch(match, SelectionCandidateMatchKind.Partial);
        Assert.Equal("partial", match.Candidates[0].Identifier);
    }

    [Fact]
    public void Matcher_Match_IdentifierContainsTarget_ReturnsEveryIdentifierCandidate()
    {
        var match = MatchInitialSnapshot("alpha",
            [
                Item("catalog-alpha-one", "One"),
                Item("other", "Other"),
                Item("catalog-alpha-two", "Two")
            ]);

        AssertMatchAtFirstAndThirdPositions(match, SelectionCandidateMatchKind.Identifier,
            ["catalog-alpha-one", "catalog-alpha-two"]);
    }

    [Fact]
    public void Matcher_Match_NoCandidate_ReturnsNoneAtSnapshotRevision()
    {
        var revision = new SelectionRevision(7);
        var snapshot = Matcher().CreateSnapshot([Item("alpha", "Alpha")], revision);

        var match = Matcher().Match(snapshot, "gamma");

        AssertNoMatch(match);
        Assert.Same(revision, match.Revision);
    }
}
