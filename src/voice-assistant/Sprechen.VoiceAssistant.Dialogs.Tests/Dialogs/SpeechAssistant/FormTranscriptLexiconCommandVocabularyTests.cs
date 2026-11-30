using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormTranscriptLexiconTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormTranscriptLexiconShapeTests))]
public sealed class FormTranscriptLexiconCommandVocabularyTests
{
    [Fact]
    public void Lexicon_CommandPolitePaddingTokens_DeAndEn_AreExactAndSelfNormalized()
    {
        var lexicon = DeserializeStrictly();

        // Diese Befehlszusätze mildern Aufforderungen ab und sind getrennt von allgemeinen
        // Füllwörtern erfasst. Die erwarteten Einträge sind auf Deutsch und Englisch begrenzt.
        Assert.Equal(
            new[] { "de", "en" },
            lexicon.CommandPolitePaddingTokensByLanguage.Keys.OrderBy(key => key, StringComparer.Ordinal));
        Assert.Equal(
            new[] { "bitte", "mal", "doch", "einmal", "kurz" },
            lexicon.CommandPolitePaddingTokensByLanguage["de"]);
        Assert.Equal(
            new[] { "please", "kindly", "just" },
            lexicon.CommandPolitePaddingTokensByLanguage["en"]);

        // Die gespeicherten Befehlszusätze müssen bereits normalisiert sein.
        Assert.All(
            lexicon.CommandPolitePaddingTokensByLanguage.Values.SelectMany(tokens => tokens),
            token => Assert.Equal(token, TextNormalizer.NormalizeForPhraseMatching(token)));
    }

    [Fact]
    public void LexiconIndex_CommandPolitePaddingTokens_UnionSpansEveryLanguageEntry()
    {
        var index = new FormTranscriptLexiconIndex(DeserializeStrictly());
        var union = index.GetCommandPolitePaddingTokens();

        // Der Index liefert die gemeinsame Menge aus den Spracheinträgen.
        Assert.Equal(
            new[] { "bitte", "doch", "einmal", "just", "kindly", "kurz", "mal", "please" },
            union.OrderBy(token => token, StringComparer.Ordinal));
    }
}
