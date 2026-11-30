using System.Collections.Immutable;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormTranscriptParserTestCollection.Name)]
public sealed class FormTranscriptParserChoiceLabelSegmentationTests
{
    private readonly IFormTranscriptParser _parser = FormTranscriptParserTestFactory.Create();

    [Fact]
    public void TryParseChoice_MultiSelect_SingleMultiWordLabel_StillMatches()
    {
        // Eine einzelne mehrteilige Bezeichnung benötigt keinen Listentrenner.
        var options = ImmutableArray.Create(
            new FormChoiceOption("email", "E-Mail"),
            new FormChoiceOption("sms", "SMS"));

        var outcome = _parser.ParseChoice("de", "E-Mail", options, allowMultiple: true);

        Assert.True(outcome.Success);
        Assert.Equal("email", outcome.CanonicalValue);
    }

    [Fact]
    public void TryParseChoice_MultiSelect_CommaLessBlobOfAdjacentLabels_DecomposesGreedily()
    {
        // Ohne Listentrenner kann der gesamte Text in aufeinanderfolgende Optionsbezeichnungen zerlegt werden.
        var options = ImmutableArray.Create(
            new FormChoiceOption("email", "E-Mail"),
            new FormChoiceOption("phone", "Telefon"),
            new FormChoiceOption("sms", "SMS"));

        var outcome = _parser.ParseChoice("de", "E mail sms", options, allowMultiple: true);

        Assert.True(outcome.Success);
        Assert.Equal("email|sms", outcome.CanonicalValue);
    }

    [Fact]
    public void TryParseChoice_MultiSelect_BlobWithUnmatchedRemainder_ReturnsFalse()
    {
        // Bleibt innerhalb eines ungetrennten Segments ein unbekanntes Wort übrig, darf der Parser nicht nur den erkannten Teil übernehmen.
        var options = ImmutableArray.Create(
            new FormChoiceOption("email", "E-Mail"),
            new FormChoiceOption("sms", "SMS"));

        var outcome = _parser.ParseChoice("de", "sms blubb", options, allowMultiple: true);

        Assert.False(outcome.Success);
    }

    [Fact]
    public void TryParseChoice_MultiSelect_GreedyDecomposition_PrefersTheLongestLabel()
    {
        // Die mehrteilige Bezeichnung „Fine settimana“ muss bei der Zerlegung als eine Option erhalten bleiben.
        var options = ImmutableArray.Create(
            new FormChoiceOption("weekend", "Fine settimana"),
            new FormChoiceOption("news", "Notizie"));

        var outcome = _parser.ParseChoice("it", "notizie fine settimana", options, allowMultiple: true);

        Assert.True(outcome.Success);
        Assert.Equal("news|weekend", outcome.CanonicalValue);
    }
}
