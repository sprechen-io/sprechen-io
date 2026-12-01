namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormTranscriptParserTestCollection.Name)]
public sealed class FormTranscriptParserSpellingCaseTests
{
    private readonly IFormTranscriptParser _parser = FormTranscriptParserTestFactory.Create();

    [Theory]
    // Die Schreibvarianten mit ß oder ss und mit oder ohne -es müssen denselben Großbuchstaben ergeben.
    [InlineData("großes m a r t a", "Marta")]
    [InlineData("groß m a r t a", "Marta")]
    [InlineData("grosses m a r t a", "Marta")]
    [InlineData("gross m a r t a", "Marta")]
    [InlineData("großes martha a r t a", "Marta")]
    public void TryParseSpelling_UppercaseMarker_UppercasesTheFollowingLetter(string transcript, string expectedValue)
    {
        var outcome = _parser.ParseSpelling("de", transcript);

        Assert.True(outcome.Success);
        Assert.Equal(expectedValue, outcome.CanonicalValue);
    }

    [Fact]
    public void TryParseSpelling_UppercaseMarkerWithClarifier_ConsumesTheWholePhrase()
    {
        // Das Erläuterungswort gehört zum markierten Buchstaben und darf keine weiteren Zeichen erzeugen.
        var outcome = _parser.ParseSpelling("de", "großes m wie martha a wie anton r wie richard t wie theodor a wie anton");

        Assert.True(outcome.Success);
        Assert.Equal("Marta", outcome.CanonicalValue);
    }

    [Fact]
    public void TryParseSpelling_LowercaseSpelling_StaysLowercase()
    {
        // Ohne Großschreibmarker bleiben die buchstabierten Zeichen klein.
        var outcome = _parser.ParseSpelling("de", "m wie martha a r t a");

        Assert.True(outcome.Success);
        Assert.Equal("marta", outcome.CanonicalValue);
    }

    [Theory]
    // Ein Großschreibmarker ohne folgenden Buchstaben wird verworfen; auch eine Ziffer übernimmt die Markierung nicht.
    [InlineData("a großes", "a")]
    [InlineData("großes 5", "5")]
    public void TryParseSpelling_LoneUppercaseMarker_IsDroppedNotSpelled(string transcript, string expectedValue)
    {
        var outcome = _parser.ParseSpelling("de", transcript);

        Assert.True(outcome.Success);
        Assert.Equal(expectedValue, outcome.CanonicalValue);
    }

    [Theory]
    // Die fünf aufgeführten Sprachen verwenden jeweils ihren eigenen Großschreibmarker.
    [InlineData("de", "großes m", "M")]
    [InlineData("en", "capital m", "M")]
    [InlineData("fr", "majuscule m", "M")]
    [InlineData("es", "mayúscula m", "M")]
    [InlineData("it", "maiuscola m", "M")]
    public void TryParseSpelling_UppercaseMarker_IsLanguageKeyed(string isoCode, string transcript, string expectedValue)
    {
        var outcome = _parser.ParseSpelling(isoCode, transcript);

        Assert.True(outcome.Success);
        Assert.Equal(expectedValue, outcome.CanonicalValue);
    }

    [Fact]
    public void TryParseSpelling_ForeignUppercaseMarker_IsSpelledNotApplied()
    {
        // Ein fremdsprachiger Marker wird als Buchstabenfolge gelesen und ändert nicht die Großschreibung.
        var outcome = _parser.ParseSpelling("en", "grosses m");

        Assert.True(outcome.Success);
        Assert.Equal("grossesm", outcome.CanonicalValue);
    }
}
