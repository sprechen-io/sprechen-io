using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormTranscriptChoiceScenario;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormTranscriptParserTestCollection.Name)]
public sealed class FormTranscriptParserChoiceListTests
{
    private readonly FormTranscriptChoiceScenario _choice = new();

    [Fact]
    public void TryParseChoice_MultiSelect_ByNames_SelectsDistinctValues()
    {
        _choice.AssertSelection("de", "alpha und beta", AlphaAndBeta, allowMultiple: true, expectedValue: "A|B");
    }

    [Theory]
    [InlineData("E-Mail, SMS")]
    [InlineData("E-Mail; SMS")]
    [InlineData("E-Mail und SMS")]
    public void TryParseChoice_MultiSelect_PunctuationAndConnective_SelectMultiWordLabels(string transcript)
    {
        // Komma und Semikolon müssen vor der Normalisierung als Grenzen ausgewertet werden, damit die mehrteilige Bezeichnung „E-Mail“ zusammenbleibt.
        _choice.AssertSelection("de", transcript, EmailPhoneAndSms, allowMultiple: true, expectedValue: "email|sms");
    }

    [Theory]
    [InlineData("fr", "alpha et beta")]
    [InlineData("es", "alpha y beta")]
    [InlineData("it", "alpha e beta")]
    public void TryParseChoice_MultiSelect_RomanceConnectives_SelectBothOptions(string isoCode, string transcript)
    {
        // Die Auswahl trennt die Optionen mit dem Bindewort der jeweils angegebenen Sprache.
        _choice.AssertSelection(isoCode, transcript, AlphaAndBeta, allowMultiple: true, expectedValue: "A|B");
    }

    [Fact]
    public void TryParseChoice_MultiSelect_ItalianConnective_DoesNotSplitInsideALabel()
    {
        // Das alleinstehende italienische „e“ trennt Optionen; der Buchstabe in „E-Mail“ gehört dagegen zur Bezeichnung.
        _choice.AssertSelection("it", "E-Mail e SMS", EmailAndSms, allowMultiple: true, expectedValue: "email|sms");
    }

    [Fact]
    public void TryParseChoice_MultiSelect_ByOrdinalParts_ReturnsFalse()
    {
        var outcome = _choice.ParseChoice("de", "2 und 1", AlphaAndBeta, allowMultiple: true);

        Assert.False(outcome.Success);
    }

    [Fact]
    public void TryParseChoice_MultiSelect_WithUnrecognizedPart_CapturesRecognizedOptions()
    {
        _choice.AssertSelection("de", "alpha und blubb und beta", AlphaAndBeta, allowMultiple: true, expectedValue: "A|B");
    }

    [Fact]
    public void TryParseChoice_MultiSelect_CanonicalPipeWireForm_RoundTripsToItself()
    {
        // Auch die mit | verbundene kanonische Mehrfachauswahl muss erneut als dieselbe Auswahl lesbar sein.
        _choice.AssertSelection("de", "email|sms", EmailPhoneAndSms, allowMultiple: true, expectedValue: "email|sms");
    }

    [Fact]
    public void TryParseChoice_MultiSelect_AllPartsUnrecognized_ReturnsFalse()
    {
        var outcome = _choice.ParseChoice("de", "blubb und blah", AlphaAndBeta, allowMultiple: true);

        Assert.False(outcome.Success);
    }
}
