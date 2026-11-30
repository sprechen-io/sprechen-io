using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.SelectionCandidateMatcherAssertions;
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
        var snapshot = CreateInitialSnapshot(
            [Item("alpha", "Alpha")]);

        var match = Matcher().Match(snapshot, target);

        AssertNoMatch(match);
        Assert.Equal(snapshot.Revision, match.Revision);
    }

    [Fact]
    public void Matcher_Match_ExactDisplayName_ReturnsUniqueExactCandidate()
    {
        var snapshot = CreateInitialSnapshot(
            [Item("alpha", "Alpha"), Item("beta", "Beta")]);

        var match = Matcher().Match(snapshot, "  ÁLPHA! ");

        AssertSingleMatch(match, SelectionCandidateMatchKind.Exact);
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
