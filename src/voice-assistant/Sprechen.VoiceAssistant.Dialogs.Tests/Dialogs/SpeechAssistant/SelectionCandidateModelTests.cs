using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.SelectionCandidateMatcherTestData;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(SelectionCandidateMatcherTests))]
public sealed class SelectionCandidateModelTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void SelectionRevision_NonPositiveValue_Throws(long value)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new SelectionRevision(value));
    }

    [Fact]
    public void SelectionRevision_InitialAndNext_AreImmutableSuccessors()
    {
        var initial = SelectionRevision.Initial;

        var next = initial.Next();

        Assert.Equal(1, initial.Value);
        Assert.Equal(2, next.Value);
        Assert.NotSame(initial, next);
    }

    [Fact]
    public void SelectionRevision_NextAtMaximum_ThrowsOverflow()
    {
        var maximum = new SelectionRevision(long.MaxValue);

        Assert.Throws<OverflowException>(() => maximum.Next());
    }

    [Fact]
    public void SelectionCandidate_Create_PreservesValidatedIdentity()
    {
        var item = Item("alpha", "Alpha");
        var revision = SelectionRevision.Initial;

        var candidate = SelectionCandidate<Tuple<string, string>>.Create(
            item,
            "alpha",
            "Alpha",
            3,
            revision);

        Assert.Same(item, candidate.Item);
        Assert.Equal("alpha", candidate.Identifier);
        Assert.Equal("Alpha", candidate.DisplayName);
        Assert.Equal(3, candidate.StableNumber);
        Assert.Same(revision, candidate.Revision);
    }

    [Fact]
    public void SelectionCandidate_Create_NullItemOrRevision_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => SelectionCandidate<Tuple<string, string>>.Create(
            null!,
            "alpha",
            "Alpha",
            1,
            SelectionRevision.Initial));
        Assert.Throws<ArgumentNullException>(() => SelectionCandidate<Tuple<string, string>>.Create(
            Item("alpha", "Alpha"),
            "alpha",
            "Alpha",
            1,
            null!));
    }

    [Theory]
    [InlineData(null, "Alpha")]
    [InlineData("", "Alpha")]
    [InlineData("  ", "Alpha")]
    [InlineData("alpha", null)]
    [InlineData("alpha", "")]
    [InlineData("alpha", "  ")]
    public void SelectionCandidate_Create_BlankIdentityOrDisplayName_Throws(
        string? identifier,
        string? displayName)
    {
        Assert.ThrowsAny<ArgumentException>(() => SelectionCandidate<Tuple<string, string>>.Create(
            Item("alpha", "Alpha"),
            identifier!,
            displayName!,
            1,
            SelectionRevision.Initial));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void SelectionCandidate_Create_NonPositiveStableNumber_Throws(int stableNumber)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => SelectionCandidate<Tuple<string, string>>.Create(
            Item("alpha", "Alpha"),
            "alpha",
            "Alpha",
            stableNumber,
            SelectionRevision.Initial));
    }

    [Fact]
    public void Match_Create_EnforcesKindCardinalityAndRevision()
    {
        var revision = SelectionRevision.Initial;
        var candidate = Candidate("one", "One", 1, revision);
        var otherRevision = revision.Next();

        Assert.Throws<ArgumentException>(() => SelectionCandidateMatch<Tuple<string, string>>.Create(
            revision,
            SelectionCandidateMatchKind.None,
            [candidate]));
        Assert.Throws<ArgumentException>(() => SelectionCandidateMatch<Tuple<string, string>>.Create(
            revision,
            SelectionCandidateMatchKind.Exact,
            []));
        Assert.Throws<ArgumentException>(() => SelectionCandidateMatch<Tuple<string, string>>.Create(
            otherRevision,
            SelectionCandidateMatchKind.Exact,
            [candidate]));
        Assert.Throws<ArgumentOutOfRangeException>(() => SelectionCandidateMatch<Tuple<string, string>>.Create(
            revision,
            (SelectionCandidateMatchKind)999,
            []));
    }

    [Fact]
    public void Match_Create_CopiesMutableInputCollection()
    {
        var revision = SelectionRevision.Initial;
        var candidate = Candidate("one", "One", 1, revision);
        var source = new List<SelectionCandidate<Tuple<string, string>>> { candidate };

        var match = SelectionCandidateMatch<Tuple<string, string>>.Create(
            revision,
            SelectionCandidateMatchKind.Exact,
            source);
        source.Clear();

        Assert.Single(match.Candidates);
        Assert.Same(candidate, match.Candidates[0]);
        Assert.Equal(revision, match.Revision);
    }
}
