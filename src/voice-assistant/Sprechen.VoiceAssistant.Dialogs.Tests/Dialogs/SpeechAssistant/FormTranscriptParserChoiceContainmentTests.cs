using System.Collections.Immutable;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormTranscriptParserTestCollection.Name)]
public sealed class FormTranscriptParserChoiceContainmentTests
{
    private readonly IFormTranscriptParser _parser = FormTranscriptParserTestFactory.Create();

    [Theory]
    [InlineData("Bayern", "BY")]
    [InlineData("Baden", "BW")]
    public void TryParseChoice_UniqueContainment_SelectsOption(string transcript, string expectedCode)
    {
        var options = ImmutableArray.Create(
            new FormChoiceOption("BY", "Bayern (Freistaat)"),
            new FormChoiceOption("BW", "Baden-Württemberg"));

        var outcome = _parser.ParseChoice("de", transcript, options, allowMultiple: false);

        Assert.True(outcome.Success);
        Assert.Equal(expectedCode, outcome.CanonicalValue);
    }

    [Fact]
    public void TryParseChoice_AmbiguousContainment_FailsListingCandidates()
    {
        var options = ImmutableArray.Create(
            new FormChoiceOption("NS", "Nordstadt"),
            new FormChoiceOption("NH", "Nordheim"));

        var outcome = _parser.ParseChoice("de", "Nord", options, allowMultiple: false);

        Assert.False(outcome.Success);
        Assert.NotNull(outcome.Failure);
        Assert.Equal(FormTranscriptParseFailureCategory.AmbiguousChoice, outcome.Failure!.Category);
        Assert.Equal(2, outcome.Failure.Candidates.Length);
        Assert.Contains("NS", outcome.Failure.Candidates);
        Assert.Contains("NH", outcome.Failure.Candidates);
    }

    [Theory]
    [InlineData("nicht Hamburg")]
    [InlineData("Nein, nicht Hamburg, Berlin")]
    public void TryParseChoice_NegatedOption_NeverContainmentSelects(string transcript)
    {
        var options = ImmutableArray.Create(
            new FormChoiceOption("BER", "Berlin"),
            new FormChoiceOption("HAM", "Hamburg"));

        var outcome = _parser.ParseChoice("de", transcript, options, allowMultiple: false);

        Assert.False(outcome.Success);
        Assert.Null(outcome.CanonicalValue);
        Assert.NotNull(outcome.Failure);
        Assert.Equal(FormTranscriptParseFailureCategory.NoMatchingOption, outcome.Failure!.Category);
    }

    [Fact]
    public void TryParseChoice_GermanNegationUnderNonGermanIso_StillVetoes()
    {
        // Die deutsche Verneinung muss auch bei englischer Spracheinstellung verhindern,
        // dass ein nur teilweise passender Ausdruck zur Auswahl einer Option führt.
        var options = ImmutableArray.Create(
            new FormChoiceOption("NS", "Nieder Sachsen"),
            new FormChoiceOption("BY", "Bayern"));

        var outcome = _parser.ParseChoice("en", "nie sachsen", options, allowMultiple: false);

        Assert.False(outcome.Success);
        Assert.Equal(FormTranscriptParseFailureCategory.NoMatchingOption, outcome.Failure!.Category);
    }

    [Fact]
    public void TryParseChoice_ExactNegativeLabel_BeatsNegationVeto()
    {
        var options = ImmutableArray.Create(
            new FormChoiceOption("NONE", "Keine Angabe"),
            new FormChoiceOption("BER", "Berlin"));

        var outcome = _parser.ParseChoice("de", "keine Angabe", options, allowMultiple: false);

        Assert.True(outcome.Success);
        Assert.Equal("NONE", outcome.CanonicalValue);
    }
}
