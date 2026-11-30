using System.Collections.Immutable;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormTranscriptParserTestCollection.Name)]
public sealed class FormTranscriptParserSingleChoiceTests
{
    private readonly IFormTranscriptParser _parser = FormTranscriptParserTestFactory.Create();

    [Fact]
    public void TryParseChoice_SingleSelect_ByNumber_SelectsOption()
    {
        var options = ImmutableArray.Create(
            new FormChoiceOption("A", "Alpha"),
            new FormChoiceOption("B", "Beta"));

        var outcome = _parser.ParseChoice("de", "2", options, allowMultiple: false);

        Assert.True(outcome.Success);
        Assert.Equal("B", outcome.CanonicalValue);
    }

    [Theory]
    // Ziffer, Zahlwort und Ordnungszahl wählen hier dieselbe, ab eins gezählte Optionsposition.
    [InlineData("3")]
    [InlineData("drei")]
    [InlineData("dritte")]
    [InlineData("die dritte")]
    public void TryParseChoice_SingleSelect_ByNumberOrOrdinal_SelectsPositionalOption(string transcript)
    {
        var options = ImmutableArray.Create(
            new FormChoiceOption("red", "Rot"),
            new FormChoiceOption("green", "Grün"),
            new FormChoiceOption("blue", "Blau"));

        var outcome = _parser.ParseChoice("de", transcript, options, allowMultiple: false);

        Assert.True(outcome.Success);
        Assert.Equal("blue", outcome.CanonicalValue);
    }

    [Fact]
    public void TryParseChoice_SingleSelect_WithUnrecognizedTranscript_ReturnsFalse()
    {
        var options = ImmutableArray.Create(
            new FormChoiceOption("A", "Alpha"),
            new FormChoiceOption("B", "Beta"));

        var outcome = _parser.ParseChoice("de", "alpha und blubb", options, allowMultiple: false);

        Assert.False(outcome.Success);
    }

    [Theory]
    [InlineData("Berlin bitte", "BER")]
    [InlineData("Option zwei", "HAM")]
    [InlineData("die zweite", "HAM")]
    [InlineData("Nummer 2", "HAM")]
    [InlineData("nummer zwei", "HAM")]
    public void TryParseChoice_SpokenOrdinalAndPoliteness_SelectsOption(string transcript, string expectedCode)
    {
        var options = ImmutableArray.Create(
            new FormChoiceOption("BER", "Berlin"),
            new FormChoiceOption("HAM", "Hamburg"));

        var outcome = _parser.ParseChoice("de", transcript, options, allowMultiple: false);

        Assert.True(outcome.Success);
        Assert.Equal(expectedCode, outcome.CanonicalValue);
    }

    [Theory]
    [InlineData("fr", "merci hamburg", "HAM")]
    [InlineData("es", "gracias hamburg", "HAM")]
    [InlineData("it", "grazie hamburg", "HAM")]
    [InlineData("en", "please hamburg", "HAM")]
    public void TryParseChoice_PerLanguageFiller_SelectsOption(string isoCode, string transcript, string expectedCode)
    {
        var options = ImmutableArray.Create(
            new FormChoiceOption("BER", "Berlin"),
            new FormChoiceOption("HAM", "Hamburg"));

        var outcome = _parser.ParseChoice(isoCode, transcript, options, allowMultiple: false);

        Assert.True(outcome.Success);
        Assert.Equal(expectedCode, outcome.CanonicalValue);
    }

    [Fact]
    public void TryParseChoice_ForeignFiller_IsNotStripped()
    {
        // Das deutsche „bitte“ wird für Französisch nicht als Füllwort entfernt und verhindert hier die Optionsauswahl.
        var options = ImmutableArray.Create(
            new FormChoiceOption("BER", "Berlin"),
            new FormChoiceOption("HAM", "Hamburg"));

        var outcome = _parser.ParseChoice("fr", "bitte hamburg", options, allowMultiple: false);

        Assert.False(outcome.Success);
    }

    [Fact]
    public void TryParseChoice_ExactLabel_BeatsOrdinalInterpretation()
    {
        var options = ImmutableArray.Create(
            new FormChoiceOption("FIRST", "1"),
            new FormChoiceOption("SECOND", "2"));

        var outcome = _parser.ParseChoice("de", "2", options, allowMultiple: false);

        Assert.True(outcome.Success);
        Assert.Equal("SECOND", outcome.CanonicalValue);
    }
}
