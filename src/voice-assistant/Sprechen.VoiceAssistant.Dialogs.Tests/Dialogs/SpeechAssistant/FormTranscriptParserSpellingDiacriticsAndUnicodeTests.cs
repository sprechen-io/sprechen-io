namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormTranscriptParserTestCollection.Name)]
public sealed class FormTranscriptParserSpellingDiacriticsAndUnicodeTests
{
    private readonly IFormTranscriptParser _parser = FormTranscriptParserTestFactory.Create();

    [Fact]
    public void TryParseSpelling_WithDiacriticsPhrases_ParsesUmlautAndAcute()
    {
        var outcome = _parser.ParseSpelling("de", "o mit umlaut e mit akut");

        Assert.True(outcome.Success);
        Assert.Equal("öé", outcome.CanonicalValue);
    }

    [Fact]
    public void TryParseSpelling_FrenchDiacriticsPhrase_ParsesUmlaut()
    {
        // Der französische Verbinder kann mit der sprachübergreifend erkannten Bezeichnung „trema“ kombiniert werden.
        var outcome = _parser.ParseSpelling("fr", "a avec trema");

        Assert.True(outcome.Success);
        Assert.Equal("ä", outcome.CanonicalValue);
    }

    [Fact]
    public void SpellingTranscriptParser_WithSharpSAndDiacritics_ParsesSpecialCharacters()
    {
        var lexicon = EmbeddedFormTranscriptLexiconProvider.Instance.GetLexicon();
        var parser = new FormSpellingTranscriptParser(new FormTranscriptLexiconIndex(lexicon));

        var outcome = parser.Parse(null, "scharfes s o mit umlaut");
        Assert.True(outcome.Success);
        Assert.Equal("ßö", outcome.CanonicalValue);
    }

    [Fact]
    public void TryParseSpelling_BmpLetter_IsOneUtf16Character()
    {
        var outcome = _parser.ParseSpelling("de", "Ω");

        Assert.True(outcome.Success);
        Assert.Equal("ω", outcome.CanonicalValue);
    }

    [Fact]
    public void TryParseSpelling_SupplementaryLetter_IsOutsideUtf16CharacterBoundary()
    {
        var outcome = _parser.ParseSpelling("de", "\U00010400");

        Assert.False(outcome.Success);
        Assert.Null(outcome.CanonicalValue);
    }

    [Fact]
    public void TryParseSpelling_CombiningSequence_NormalizesRatherThanPreservingOneSemanticCharacter()
    {
        var outcome = _parser.ParseSpelling("de", "e\u0301");

        Assert.True(outcome.Success);
        Assert.Equal("e", outcome.CanonicalValue);
    }
}
