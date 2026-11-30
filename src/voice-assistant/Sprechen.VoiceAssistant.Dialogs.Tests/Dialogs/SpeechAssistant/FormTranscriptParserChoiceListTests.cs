using System.Collections.Immutable;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormTranscriptParserTestCollection.Name)]
public sealed class FormTranscriptParserChoiceListTests
{
    private readonly IFormTranscriptParser _parser = FormTranscriptParserTestFactory.Create();

    [Fact]
    public void TryParseChoice_MultiSelect_ByNames_SelectsDistinctValues()
    {
        var options = ImmutableArray.Create(
            new FormChoiceOption("A", "Alpha"),
            new FormChoiceOption("B", "Beta"));

        var outcome = _parser.ParseChoice("de", "alpha und beta", options, allowMultiple: true);

        Assert.True(outcome.Success);
        Assert.Equal("A|B", outcome.CanonicalValue);
    }

    [Theory]
    [InlineData("E-Mail, SMS")]
    [InlineData("E-Mail; SMS")]
    [InlineData("E-Mail und SMS")]
    public void TryParseChoice_MultiSelect_PunctuationAndConnective_SelectMultiWordLabels(string transcript)
    {
        // Komma und Semikolon müssen vor der Normalisierung als Grenzen ausgewertet werden, damit die mehrteilige Bezeichnung „E-Mail“ zusammenbleibt.
        var options = ImmutableArray.Create(
            new FormChoiceOption("email", "E-Mail"),
            new FormChoiceOption("phone", "Telefon"),
            new FormChoiceOption("sms", "SMS"));

        var outcome = _parser.ParseChoice("de", transcript, options, allowMultiple: true);

        Assert.True(outcome.Success);
        Assert.Equal("email|sms", outcome.CanonicalValue);
    }

    [Theory]
    [InlineData("fr", "alpha et beta")]
    [InlineData("es", "alpha y beta")]
    [InlineData("it", "alpha e beta")]
    public void TryParseChoice_MultiSelect_RomanceConnectives_SelectBothOptions(string isoCode, string transcript)
    {
        // Die Auswahl trennt die Optionen mit dem Bindewort der jeweils angegebenen Sprache.
        var options = ImmutableArray.Create(
            new FormChoiceOption("A", "Alpha"),
            new FormChoiceOption("B", "Beta"));

        var outcome = _parser.ParseChoice(isoCode, transcript, options, allowMultiple: true);

        Assert.True(outcome.Success);
        Assert.Equal("A|B", outcome.CanonicalValue);
    }

    [Fact]
    public void TryParseChoice_MultiSelect_ItalianConnective_DoesNotSplitInsideALabel()
    {
        // Das alleinstehende italienische „e“ trennt Optionen; der Buchstabe in „E-Mail“ gehört dagegen zur Bezeichnung.
        var options = ImmutableArray.Create(
            new FormChoiceOption("email", "E-Mail"),
            new FormChoiceOption("sms", "SMS"));

        var outcome = _parser.ParseChoice("it", "E-Mail e SMS", options, allowMultiple: true);

        Assert.True(outcome.Success);
        Assert.Equal("email|sms", outcome.CanonicalValue);
    }

    [Fact]
    public void TryParseChoice_MultiSelect_ByOrdinalParts_ReturnsFalse()
    {
        var options = ImmutableArray.Create(
            new FormChoiceOption("A", "Alpha"),
            new FormChoiceOption("B", "Beta"));

        var outcome = _parser.ParseChoice("de", "2 und 1", options, allowMultiple: true);

        Assert.False(outcome.Success);
    }

    [Fact]
    public void TryParseChoice_MultiSelect_WithUnrecognizedPart_CapturesRecognizedOptions()
    {
        var options = ImmutableArray.Create(
            new FormChoiceOption("A", "Alpha"),
            new FormChoiceOption("B", "Beta"));

        var outcome = _parser.ParseChoice("de", "alpha und blubb und beta", options, allowMultiple: true);

        Assert.True(outcome.Success);
        Assert.Equal("A|B", outcome.CanonicalValue);
    }

    [Fact]
    public void TryParseChoice_MultiSelect_CanonicalPipeWireForm_RoundTripsToItself()
    {
        // Auch die mit | verbundene kanonische Mehrfachauswahl muss erneut als dieselbe Auswahl lesbar sein.
        var options = ImmutableArray.Create(
            new FormChoiceOption("email", "E-Mail"),
            new FormChoiceOption("phone", "Telefon"),
            new FormChoiceOption("sms", "SMS"));

        var outcome = _parser.ParseChoice("de", "email|sms", options, allowMultiple: true);

        Assert.True(outcome.Success);
        Assert.Equal("email|sms", outcome.CanonicalValue);
    }

    [Fact]
    public void TryParseChoice_MultiSelect_AllPartsUnrecognized_ReturnsFalse()
    {
        var options = ImmutableArray.Create(
            new FormChoiceOption("A", "Alpha"),
            new FormChoiceOption("B", "Beta"));

        var outcome = _parser.ParseChoice("de", "blubb und blah", options, allowMultiple: true);

        Assert.False(outcome.Success);
    }
}
