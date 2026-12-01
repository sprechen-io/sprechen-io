using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormTranscriptChoiceScenario;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormTranscriptParserTestCollection.Name)]
public sealed class FormTranscriptParserSingleChoiceTests
{
    private readonly FormTranscriptChoiceScenario _choice = new();

    [Fact]
    public void TryParseChoice_SingleSelect_ByNumber_SelectsOption()
    {
        _choice.AssertSelection("de", "2", AlphaAndBeta, allowMultiple: false, expectedValue: "B");
    }

    [Theory]
    // Ziffer, Zahlwort und Ordnungszahl wählen hier dieselbe, ab eins gezählte Optionsposition.
    [InlineData("3")]
    [InlineData("drei")]
    [InlineData("dritte")]
    [InlineData("die dritte")]
    public void TryParseChoice_SingleSelect_ByNumberOrOrdinal_SelectsPositionalOption(string transcript)
    {
        var options = CreateOptions(
            ("red", "Rot"),
            ("green", "Grün"),
            ("blue", "Blau"));

        _choice.AssertSelection("de", transcript, options, allowMultiple: false, expectedValue: "blue");
    }

    [Fact]
    public void TryParseChoice_SingleSelect_WithUnrecognizedTranscript_ReturnsFalse()
    {
        var outcome = _choice.ParseChoice("de", "alpha und blubb", AlphaAndBeta, allowMultiple: false);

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
        _choice.AssertSelection("de", transcript, BerlinAndHamburg, allowMultiple: false, expectedValue: expectedCode);
    }

    [Theory]
    [InlineData("fr", "merci hamburg", "HAM")]
    [InlineData("es", "gracias hamburg", "HAM")]
    [InlineData("it", "grazie hamburg", "HAM")]
    [InlineData("en", "please hamburg", "HAM")]
    public void TryParseChoice_PerLanguageFiller_SelectsOption(string isoCode, string transcript, string expectedCode)
    {
        _choice.AssertSelection(isoCode, transcript, BerlinAndHamburg, allowMultiple: false, expectedValue: expectedCode);
    }

    [Fact]
    public void TryParseChoice_ForeignFiller_IsNotStripped()
    {
        // Das deutsche „bitte“ wird für Französisch nicht als Füllwort entfernt und verhindert hier die Optionsauswahl.
        var outcome = _choice.ParseChoice("fr", "bitte hamburg", BerlinAndHamburg, allowMultiple: false);

        Assert.False(outcome.Success);
    }

    [Fact]
    public void TryParseChoice_ExactLabel_BeatsOrdinalInterpretation()
    {
        var options = CreateOptions(
            ("FIRST", "1"),
            ("SECOND", "2"));

        _choice.AssertSelection("de", "2", options, allowMultiple: false, expectedValue: "SECOND");
    }
}
