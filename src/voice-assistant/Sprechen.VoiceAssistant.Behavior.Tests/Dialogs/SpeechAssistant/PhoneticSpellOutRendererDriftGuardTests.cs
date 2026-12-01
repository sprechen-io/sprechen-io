using Sprechen.VoiceAssistant.InputParsing.Dialogs.SpeechAssistant;
using Xunit;

namespace Sprechen.VoiceAssistant.Behavior.Tests.Dialogs.SpeechAssistant;

/// <summary>
/// Gleicht die Buchstabieralphabete des Renderers mit spellingTokens im Lexikon ab.
/// Jedes ausgegebene Buchstabierwort muss dort auf denselben Buchstaben zurückführen; die Alphabete müssen a bis z abdecken.
/// </summary>
[Collection(nameof(PhoneticSpellOutRendererDriftGuardTests))]
public sealed class PhoneticSpellOutRendererDriftGuardTests
{
    [Fact]
    public void ReverseProjection_EqualsLexiconSpellingTokens()
    {
        var lexicon = EmbeddedFormTranscriptLexiconProvider.Instance.GetLexicon();
        var renderer = new PhoneticSpellOutRenderer(EmbeddedFormTranscriptLexiconProvider.Instance);

        // Jedes ausgegebene Buchstabierwort muss im Lexikon zum selben Buchstaben zurückführen.
        foreach (var (letter, word) in renderer.LetterToWord)
        {
            Assert.True(
                lexicon.SpellingTokens.TryGetValue(word.ToLowerInvariant(), out var mappedLetter),
                $"Renderer word '{word}' for '{letter}' is not a key of the canonical lexicon spellingTokens.");
            Assert.Equal(letter.ToString(), mappedLetter);
        }
    }

    [Fact]
    public void ReverseProjection_CoversEveryLatinLetter()
    {
        var renderer = new PhoneticSpellOutRenderer(EmbeddedFormTranscriptLexiconProvider.Instance);


        for (var letter = 'a'; letter <= 'z'; letter++)
        {
            Assert.True(renderer.LetterToWord.ContainsKey(letter), $"Missing phonetic word for '{letter}'.");
        }
    }

    [Fact]
    public void EveryPerLanguageAlphabet_RoundTripsThroughLexiconAndCoversEveryLetter()
    {
        var lexicon = EmbeddedFormTranscriptLexiconProvider.Instance.GetLexicon();
        var renderer = new PhoneticSpellOutRenderer(EmbeddedFormTranscriptLexiconProvider.Instance);

        // Jedes aufgeführte Alphabet muss a bis z abdecken und seine Wörter müssen im Lexikon auf dieselben Buchstaben zurückführen.
        foreach (var (alphabetName, alphabet) in renderer.SpellingAlphabets)
        {
            for (var letter = 'a'; letter <= 'z'; letter++)
            {
                Assert.True(alphabet.ContainsKey(letter), $"Alphabet '{alphabetName}' is missing a word for '{letter}'.");
            }

            foreach (var (letter, word) in alphabet)
            {
                Assert.True(
                    lexicon.SpellingTokens.TryGetValue(word.ToLowerInvariant(), out var mappedLetter),
                    $"Alphabet '{alphabetName}' word '{word}' for '{letter}' is not a key of the canonical lexicon spellingTokens.");
                Assert.Equal(letter.ToString(), mappedLetter);
            }
        }
    }
}
