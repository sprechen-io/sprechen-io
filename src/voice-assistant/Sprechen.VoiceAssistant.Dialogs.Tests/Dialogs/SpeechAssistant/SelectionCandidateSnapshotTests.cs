using System.Collections.Immutable;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.SelectionCandidateMatcherTestData;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(SelectionCandidateMatcherTests))]
public sealed class SelectionCandidateSnapshotTests
{
    [Fact]
    public void Snapshot_Create_AllowsEmptyInitialCatalog()
    {
        var snapshot = SelectionCandidateSnapshot<Tuple<string, string>>.Create(
            SelectionRevision.Initial,
            []);

        Assert.Empty(snapshot);
        Assert.Equal(SelectionRevision.Initial, snapshot.Revision);
        Assert.False(snapshot.Candidates.IsDefault);
    }

    [Fact]
    public void Snapshot_Create_NullDefaultOrNullElement_Throws()
    {
        ImmutableArray<SelectionCandidate<Tuple<string, string>>> defaultCandidates = default;

        Assert.Throws<ArgumentNullException>(() => SelectionCandidateSnapshot<Tuple<string, string>>.Create(
            SelectionRevision.Initial,
            null!));
        Assert.Throws<ArgumentException>(() => SelectionCandidateSnapshot<Tuple<string, string>>.Create(
            SelectionRevision.Initial,
            defaultCandidates));
        Assert.Throws<ArgumentException>(() => SelectionCandidateSnapshot<Tuple<string, string>>.Create(
            SelectionRevision.Initial,
            new SelectionCandidate<Tuple<string, string>>[] { null! }));
    }

    [Fact]
    public void Snapshot_Create_MismatchedRevision_Throws()
    {
        var candidate = Candidate("alpha", "Alpha", 1, new SelectionRevision(2));

        Assert.Throws<ArgumentException>(() => SelectionCandidateSnapshot<Tuple<string, string>>.Create(
            SelectionRevision.Initial,
            [candidate]));
    }

    [Fact]
    public void Snapshot_Create_DuplicateOrdinalIdentifierOrStableNumber_Throws()
    {
        var revision = SelectionRevision.Initial;
        var first = Candidate("alpha", "Alpha", 1, revision);
        var duplicateIdentifier = Candidate("alpha", "Other", 2, revision);
        var duplicateNumber = Candidate("beta", "Beta", 1, revision);

        Assert.Throws<ArgumentException>(() => SelectionCandidateSnapshot<Tuple<string, string>>.Create(
            revision,
            [first, duplicateIdentifier]));
        Assert.Throws<ArgumentException>(() => SelectionCandidateSnapshot<Tuple<string, string>>.Create(
            revision,
            [first, duplicateNumber]));
    }

    [Fact]
    public void Snapshot_Create_OrdinalIdentifierValidation_RemainsCaseSensitive()
    {
        var revision = SelectionRevision.Initial;

        var snapshot = SelectionCandidateSnapshot<Tuple<string, string>>.Create(
            revision,
            [
                Candidate("alpha", "Alpha", 1, revision),
                Candidate("ALPHA", "Other", 2, revision)
            ]);

        Assert.Equal(2, snapshot.Count);
    }

    [Fact]
    public void Snapshot_Create_CopiesMutableInputCollection()
    {
        var revision = SelectionRevision.Initial;
        var first = Candidate("alpha", "Alpha", 1, revision);
        var source = new List<SelectionCandidate<Tuple<string, string>>> { first };

        var snapshot = SelectionCandidateSnapshot<Tuple<string, string>>.Create(revision, source);
        source.Clear();

        Assert.Single(snapshot);
        Assert.Same(first, snapshot[0]);
    }

    [Fact]
    public void Snapshot_Retain_PreservesRevisionSourceOrderNumbersAndInstances()
    {
        var revision = SelectionRevision.Initial;
        var snapshot = SelectionCandidateSnapshot<Tuple<string, string>>.Create(
            revision,
            [
                Candidate("one", "One", 1, revision),
                Candidate("two", "Two", 2, revision),
                Candidate("three", "Three", 3, revision)
            ]);

        var retained = snapshot.Retain([snapshot[2], snapshot[0]]);

        Assert.Same(revision, retained.Revision);
        Assert.Equal([1, 3], retained.Candidates.Select(candidate => candidate.StableNumber));
        Assert.Same(snapshot[0], retained[0]);
        Assert.Same(snapshot[2], retained[1]);
    }

    [Fact]
    public void Snapshot_Retain_RejectsDuplicateForeignOrStaleCandidate()
    {
        var revision = SelectionRevision.Initial;
        var candidate = Candidate("one", "One", 1, revision);
        var snapshot = SelectionCandidateSnapshot<Tuple<string, string>>.Create(revision, [candidate]);
        var foreign = Candidate("one", "One", 1, revision);
        var stale = Candidate("one", "One", 1, revision.Next());

        Assert.Throws<ArgumentException>(() => snapshot.Retain([candidate, candidate]));
        Assert.Throws<ArgumentException>(() => snapshot.Retain([foreign]));
        Assert.Throws<ArgumentException>(() => snapshot.Retain([stale]));
    }

    [Fact]
    public void Snapshot_Revise_ClonesRetainedCandidatesOntoHigherRevision()
    {
        var revision = SelectionRevision.Initial;
        var snapshot = SelectionCandidateSnapshot<Tuple<string, string>>.Create(
            revision,
            [
                Candidate("one", "One", 1, revision),
                Candidate("two", "Two", 2, revision),
                Candidate("three", "Three", 3, revision)
            ]);
        var higherRevision = new SelectionRevision(5);

        var revised = snapshot.Revise(higherRevision, [snapshot[2], snapshot[0]]);

        Assert.Same(higherRevision, revised.Revision);
        Assert.Equal([1, 3], revised.Candidates.Select(candidate => candidate.StableNumber));
        Assert.All(revised, candidate => Assert.Same(higherRevision, candidate.Revision));
        Assert.Same(snapshot[0].Item, revised[0].Item);
        Assert.Same(snapshot[2].Item, revised[1].Item);
        Assert.Equal(snapshot[0].Identifier, revised[0].Identifier);
        Assert.Equal(snapshot[2].DisplayName, revised[1].DisplayName);
        Assert.NotSame(snapshot[0], revised[0]);
        Assert.NotSame(snapshot[2], revised[1]);
        Assert.Same(revision, snapshot.Revision);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(0)]
    public void Snapshot_Revise_EqualOrLowerRevision_Throws(long value)
    {
        var revision = new SelectionRevision(2);
        var candidate = Candidate("one", "One", 1, revision);
        var snapshot = SelectionCandidateSnapshot<Tuple<string, string>>.Create(revision, [candidate]);
        var requested = value == 0 ? SelectionRevision.Initial : new SelectionRevision(2);

        Assert.Throws<ArgumentException>(() => snapshot.Revise(requested, [candidate]));
    }
}
