using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormTranscriptChoiceScenario;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormTranscriptParserTestCollection.Name)]
public sealed class FormTranscriptParserChoiceLabelSegmentationTests
{
    private readonly FormTranscriptChoiceScenario _choice = new();

    [Fact]
    public void TryParseChoice_MultiSelect_SingleMultiWordLabel_StillMatches()
    {
        // Eine einzelne mehrteilige Bezeichnung benötigt keinen Listentrenner.
        _choice.AssertSelection("de", "E-Mail", EmailAndSms, allowMultiple: true, expectedValue: "email");
    }

    [Fact]
    public void TryParseChoice_MultiSelect_CommaLessBlobOfAdjacentLabels_DecomposesGreedily()
    {
        // Ohne Listentrenner kann der gesamte Text in aufeinanderfolgende Optionsbezeichnungen zerlegt werden.
        _choice.AssertSelection("de", "E mail sms", EmailPhoneAndSms, allowMultiple: true, expectedValue: "email|sms");
    }

    [Fact]
    public void TryParseChoice_MultiSelect_BlobWithUnmatchedRemainder_ReturnsFalse()
    {
        // Bleibt innerhalb eines ungetrennten Segments ein unbekanntes Wort übrig, darf der Parser nicht nur den erkannten Teil übernehmen.
        var outcome = _choice.ParseChoice("de", "sms blubb", EmailAndSms, allowMultiple: true);

        Assert.False(outcome.Success);
    }

    [Fact]
    public void TryParseChoice_MultiSelect_GreedyDecomposition_PrefersTheLongestLabel()
    {
        // Die mehrteilige Bezeichnung „Fine settimana“ muss bei der Zerlegung als eine Option erhalten bleiben.
        var options = CreateOptions(
            ("weekend", "Fine settimana"),
            ("news", "Notizie"));

        _choice.AssertSelection("it", "notizie fine settimana", options, allowMultiple: true, expectedValue: "news|weekend");
    }
}
