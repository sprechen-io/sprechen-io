using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormTranscriptChoiceScenario;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormTranscriptParserTestCollection.Name)]
public sealed class FormTranscriptParserChoiceContainmentTests
{
    private readonly FormTranscriptChoiceScenario _choice = new();

    [Theory]
    [InlineData("Bayern", "BY")]
    [InlineData("Baden", "BW")]
    public void TryParseChoice_UniqueContainment_SelectsOption(string transcript, string expectedCode)
    {
        var options = CreateOptions(
            ("BY", "Bayern (Freistaat)"),
            ("BW", "Baden-Württemberg"));

        _choice.AssertSelection("de", transcript, options, allowMultiple: false, expectedValue: expectedCode);
    }

    [Fact]
    public void TryParseChoice_AmbiguousContainment_FailsListingCandidates()
    {
        var options = CreateOptions(
            ("NS", "Nordstadt"),
            ("NH", "Nordheim"));

        var outcome = _choice.ParseChoice("de", "Nord", options, allowMultiple: false);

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
        var outcome = _choice.ParseChoice("de", transcript, BerlinAndHamburg, allowMultiple: false);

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
        var options = CreateOptions(
            ("NS", "Nieder Sachsen"),
            ("BY", "Bayern"));

        var outcome = _choice.ParseChoice("en", "nie sachsen", options, allowMultiple: false);

        Assert.False(outcome.Success);
        Assert.Equal(FormTranscriptParseFailureCategory.NoMatchingOption, outcome.Failure!.Category);
    }

    [Fact]
    public void TryParseChoice_ExactNegativeLabel_BeatsNegationVeto()
    {
        var options = CreateOptions(
            ("NONE", "Keine Angabe"),
            ("BER", "Berlin"));

        _choice.AssertSelection("de", "keine Angabe", options, allowMultiple: false, expectedValue: "NONE");
    }
}
