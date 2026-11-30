using System.Text.Json;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormTranscriptLexiconTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormTranscriptLexiconShapeTests))]
public sealed class FormTranscriptLexiconShapeTests
{
    [Fact]
    public void Lexicon_DeserializesStrictly_WithNoUnmappedMembers()
    {
        var lexicon = DeserializeStrictly();

        Assert.NotNull(lexicon);
    }

    [Fact]
    public void Lexicon_RequiredSections_ArePresentAndNonEmpty()
    {
        var lexicon = DeserializeStrictly();

        Assert.NotEmpty(lexicon.SpellingTokens);
        Assert.NotEmpty(lexicon.SpellingAlphabets);
        Assert.NotEmpty(lexicon.SpokenSpellingFormatByLanguage);
        Assert.NotEmpty(lexicon.UmlautDescriptors);
        Assert.NotEmpty(lexicon.AcuteDescriptors);
        Assert.NotEmpty(lexicon.UmlautByBaseToken);
        Assert.NotEmpty(lexicon.AcuteByBaseToken);
        foreach (var isoCode in new[] { "de", "en", "fr", "es", "it" })
        {
            Assert.True(
                lexicon.FillerTokensByLanguage.TryGetValue(isoCode, out var fillerTokens) && fillerTokens.Length > 0,
                $"fillerTokensByLanguage must carry a non-empty set for '{isoCode}'.");
            Assert.True(
                lexicon.SpellingConnectorsByLanguage.TryGetValue(isoCode, out var spellingConnectors) && spellingConnectors.Length > 0,
                $"spellingConnectorsByLanguage must carry a non-empty set for '{isoCode}'.");
            Assert.True(
                lexicon.DiacriticsConnectorTokensByLanguage.TryGetValue(isoCode, out var diacriticsConnectors) && diacriticsConnectors.Length > 0,
                $"diacriticsConnectorTokensByLanguage must carry a non-empty set for '{isoCode}'.");
        }
        Assert.True(lexicon.NumberWordsByLanguage.ContainsKey("de"));
        Assert.True(lexicon.NumberWordsByLanguage.ContainsKey("en"));
        foreach (var isoCode in new[] { "de", "en" })
        {
            var numberWords = lexicon.NumberWordsByLanguage[isoCode];
            Assert.NotEmpty(numberWords.Units);
            Assert.NotEmpty(numberWords.Teens);
            Assert.NotEmpty(numberWords.Tens);
            Assert.NotEmpty(numberWords.Scales);
        }
    }

    [Fact]
    public void LexiconIndex_RejectsIncompleteOutputAlphabet()
    {
        var lexicon = DeserializeStrictly();
        lexicon.SpellingAlphabets["german"].LetterWords.Remove("z");

        Assert.Throws<InvalidOperationException>(() => new FormTranscriptLexiconIndex(lexicon));
    }

    [Fact]
    public void LexiconIndex_RejectsOutputWordThatDoesNotRoundTripThroughAcceptedInput()
    {
        var lexicon = DeserializeStrictly();
        lexicon.SpellingAlphabets["nato"].LetterWords["a"] = "Berta";

        var exception = Assert.Throws<InvalidOperationException>(() => new FormTranscriptLexiconIndex(lexicon));
        Assert.Contains("does not round-trip", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void LexiconIndex_RejectsUnknownAlphabetReferenceOrIncompleteCharacterNames()
    {
        var unknownAlphabet = DeserializeStrictly();
        unknownAlphabet.SpokenSpellingFormatByLanguage["en"] = new FormSpokenSpellingFormatWords
        {
            Alphabet = "unknown",
            Connector = "for",
            UppercaseMarker = "capital",
            CharacterNames = new Dictionary<string, string>
            {
                ["."] = "dot", ["@"] = "at sign", ["-"] = "dash", ["_"] = "underscore",
            },
        };
        Assert.Throws<InvalidOperationException>(() => new FormTranscriptLexiconIndex(unknownAlphabet));

        var missingCharacter = DeserializeStrictly();
        missingCharacter.SpokenSpellingFormatByLanguage["en"].CharacterNames.Remove("@");
        Assert.Throws<InvalidOperationException>(() => new FormTranscriptLexiconIndex(missingCharacter));
    }

    [Theory]
    [InlineData("yesNoByLanguage")]
    [InlineData("choiceNegationTokens")]
    [InlineData("choiceFillerTokens")]
    [InlineData("spellingNoiseTokens")]
    [InlineData("spellingConnectors")]
    [InlineData("diacriticsConnectorTokens")]
    [InlineData("digitModeAliasesByLanguage")]
    public void Lexicon_DoesNotContainRemovedSection(string removedKey)
    {
        using var document = JsonDocument.Parse(LexiconJson);

        Assert.False(
            document.RootElement.TryGetProperty(removedKey, out _),
            $"The lexicon must not contain the '{removedKey}' section.");
    }
}
