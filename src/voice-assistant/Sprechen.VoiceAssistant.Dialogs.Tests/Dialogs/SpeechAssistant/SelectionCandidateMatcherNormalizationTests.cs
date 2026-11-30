using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.SelectionCandidateMatcherTestData;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(SelectionCandidateMatcherTests))]
public sealed class SelectionCandidateMatcherNormalizationTests
{
    [Theory]
    [InlineData(null, "Alpha")]
    [InlineData("", "Alpha")]
    [InlineData("  ", "Alpha")]
    [InlineData("...", "Alpha")]
    [InlineData("alpha", null)]
    [InlineData("alpha", "")]
    [InlineData("alpha", "  ")]
    [InlineData("alpha", "...")]
    public void Matcher_CreateSnapshot_BlankOrCompactEmptyProjection_Throws(
        string? identifier,
        string? displayName)
    {
        var item = Tuple.Create(identifier!, displayName!);

        Assert.Throws<ArgumentException>(() => Matcher().CreateSnapshot(
            [item],
            SelectionRevision.Initial));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("?!...")]
    public void Matcher_Match_BlankOrCompactEmptyTarget_ReturnsNone(string? target)
    {
        var snapshot = Matcher().CreateSnapshot(
            [Item("alpha", "Alpha")],
            SelectionRevision.Initial);

        var match = Matcher().Match(snapshot, target);

        Assert.Equal(SelectionCandidateMatchKind.None, match.Kind);
        Assert.Empty(match.Candidates);
        Assert.Equal(snapshot.Revision, match.Revision);
    }

    [Fact]
    public void Matcher_Match_ExactDisplayName_ReturnsUniqueExactCandidate()
    {
        var snapshot = Matcher().CreateSnapshot(
            [Item("alpha", "Alpha"), Item("beta", "Beta")],
            SelectionRevision.Initial);

        var match = Matcher().Match(snapshot, "  ÁLPHA! ");

        Assert.Equal(SelectionCandidateMatchKind.Exact, match.Kind);
        Assert.Single(match.Candidates);
        Assert.Same(snapshot[0], match.Candidates[0]);
    }

    [Fact]
    public void Matcher_Match_ManualNonCompactCandidateProjection_FailsFast()
    {
        var revision = SelectionRevision.Initial;
        var snapshot = SelectionCandidateSnapshot<Tuple<string, string>>.Create(
            revision,
            [SelectionCandidate<Tuple<string, string>>.Create(
                Item("candidate", "..."),
                "candidate",
                "...",
                1,
                revision)]);

        Assert.Throws<ArgumentException>(() => Matcher().Match(snapshot, "candidate"));
    }
}
