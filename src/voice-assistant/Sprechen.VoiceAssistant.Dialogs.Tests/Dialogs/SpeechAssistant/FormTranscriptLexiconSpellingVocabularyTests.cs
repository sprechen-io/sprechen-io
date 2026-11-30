using System.Text.Json;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormTranscriptLexiconTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormTranscriptLexiconShapeTests))]
public sealed class FormTranscriptLexiconSpellingVocabularyTests
{
    [Fact]
    public void Lexicon_SpokenSpellingFormats_SelectModeledAlphabetsByLocale()
    {
        var lexicon = DeserializeStrictly();

        Assert.Equal("german", lexicon.SpokenSpellingFormatByLanguage["de"].Alphabet);
        foreach (var isoCode in new[] { "en", "fr", "es", "it" })
        {
            Assert.Equal("nato", lexicon.SpokenSpellingFormatByLanguage[isoCode].Alphabet);
        }
    }

    [Fact]
    public void Lexicon_SpokenSpellingOutput_HasTwoCompleteAlphabetsAndFiveFormats()
    {
        using var document = JsonDocument.Parse(LexiconJson);
        var root = document.RootElement;
        var alphabets = root.GetProperty("spellingAlphabets");
        var formats = root.GetProperty("spokenSpellingFormatByLanguage");

        Assert.Equal(
            new[] { "german", "nato" },
            alphabets.EnumerateObject().Select(property => property.Name).Order(StringComparer.Ordinal));
        foreach (var alphabet in alphabets.EnumerateObject())
        {
            var letterWords = alphabet.Value.GetProperty("letterWords");
            Assert.Equal(26, letterWords.EnumerateObject().Count());
            for (var letter = 'a'; letter <= 'z'; letter++)
            {
                Assert.True(letterWords.TryGetProperty(letter.ToString(), out var word));
                Assert.False(string.IsNullOrWhiteSpace(word.GetString()));
            }
        }

        Assert.Equal(
            new[] { "de", "en", "es", "fr", "it" },
            formats.EnumerateObject().Select(property => property.Name).Order(StringComparer.Ordinal));
        foreach (var format in formats.EnumerateObject())
        {
            Assert.True(alphabets.TryGetProperty(format.Value.GetProperty("alphabet").GetString()!, out _));
            Assert.False(string.IsNullOrWhiteSpace(format.Value.GetProperty("connector").GetString()));
            Assert.False(string.IsNullOrWhiteSpace(format.Value.GetProperty("uppercaseMarker").GetString()));
            var characterNames = format.Value.GetProperty("characterNames");
            Assert.Equal(
                new[] { "-", ".", "@", "_" },
                characterNames.EnumerateObject().Select(property => property.Name).Order(StringComparer.Ordinal));
            Assert.All(characterNames.EnumerateObject(), property => Assert.False(string.IsNullOrWhiteSpace(property.Value.GetString())));
        }
    }

    [Fact]
    public void Lexicon_EverySpellingTokenValue_IsExactlyOneCharacterOrDigit()
    {
        var lexicon = DeserializeStrictly();

        Assert.All(lexicon.SpellingTokens.Values, value => Assert.Equal(1, value.Length));
    }

    [Fact]
    public void Lexicon_SpokenOutputConnectors_ArePresentInTheInputConnectorTables()
    {
        var lexicon = DeserializeStrictly();

        foreach (var isoCode in new[] { "de", "en", "fr", "es", "it" })
        {
            var connector = lexicon.SpokenSpellingFormatByLanguage[isoCode].Connector;
            Assert.Contains(connector, lexicon.SpellingConnectorsByLanguage[isoCode]);
        }
    }

    [Fact]
    public void Lexicon_SpokenOutputUppercaseMarkers_ArePresentInTheInputMarkerTables()
    {
        var lexicon = DeserializeStrictly();

        foreach (var isoCode in new[] { "de", "en", "fr", "es", "it" })
        {
            var foldedMarker = TextNormalizer.NormalizeForPhraseMatching(
                lexicon.SpokenSpellingFormatByLanguage[isoCode].UppercaseMarker);
            Assert.Contains(
                foldedMarker,
                lexicon.UppercaseMarkersByLanguage[isoCode].Select(word => TextNormalizer.NormalizeForPhraseMatching(word)));
        }
    }
}
