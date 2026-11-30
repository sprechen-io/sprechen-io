using System.Collections.Immutable;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.SelectionCandidateMatcherTestData;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(SelectionCandidateMatcherTests))]
public sealed class SelectionCandidateMatcherCatalogTests
{
    [Fact]
    public void Matcher_Constructor_NullDependency_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new SelectionCandidateMatcher<Tuple<string, string>>(
            null!,
            static item => item.Item2,
            TextNormalizer.NormalizeForCompactMatching));
        Assert.Throws<ArgumentNullException>(() => new SelectionCandidateMatcher<Tuple<string, string>>(
            static item => item.Item1,
            null!,
            TextNormalizer.NormalizeForCompactMatching));
        Assert.Throws<ArgumentNullException>(() => new SelectionCandidateMatcher<Tuple<string, string>>(
            static item => item.Item1,
            static item => item.Item2,
            null!));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(5)]
    public void Matcher_CreateSnapshot_AssignsStableSourceNumbers_ForZeroOneAndMany(int count)
    {
        var items = Enumerable.Range(1, count)
            .Select(number => Item($"id-{number}", $"Item {number}"))
            .ToArray();

        var snapshot = Matcher().CreateSnapshot(items, SelectionRevision.Initial);

        Assert.Equal(count, snapshot.Count);
        Assert.Equal(
            Enumerable.Range(1, count),
            snapshot.Candidates.Select(candidate => candidate.StableNumber));
        Assert.Equal(items, snapshot.Candidates.Select(candidate => candidate.Item));
    }

    [Fact]
    public void Matcher_CreateSnapshot_NullDefaultOrNullItem_Throws()
    {
        ImmutableArray<Tuple<string, string>> defaultItems = default;

        Assert.Throws<ArgumentNullException>(() => Matcher().CreateSnapshot(null!, SelectionRevision.Initial));
        Assert.Throws<ArgumentException>(() => Matcher().CreateSnapshot(defaultItems, SelectionRevision.Initial));
        Assert.Throws<ArgumentException>(() => Matcher().CreateSnapshot(
            new Tuple<string, string>[] { null! },
            SelectionRevision.Initial));
    }

    [Fact]
    public void Matcher_CreateSnapshot_DuplicateIdentifierIsOrdinalAndFailsFast()
    {
        var matcher = Matcher();

        Assert.Throws<ArgumentException>(() => matcher.CreateSnapshot(
            [Item("alpha", "One"), Item("alpha", "Two")],
            SelectionRevision.Initial));

        var caseDistinct = matcher.CreateSnapshot(
            [Item("alpha", "One"), Item("ALPHA", "Two")],
            SelectionRevision.Initial);
        Assert.Equal(2, caseDistinct.Count);
    }

    [Fact]
    public void Matcher_CreateSnapshot_CopiesMutableCatalogCollection()
    {
        var first = Item("one", "One");
        var source = new List<Tuple<string, string>> { first };

        var snapshot = Matcher().CreateSnapshot(source, SelectionRevision.Initial);
        source.Clear();

        Assert.Single(snapshot);
        Assert.Same(first, snapshot[0].Item);
    }
}
