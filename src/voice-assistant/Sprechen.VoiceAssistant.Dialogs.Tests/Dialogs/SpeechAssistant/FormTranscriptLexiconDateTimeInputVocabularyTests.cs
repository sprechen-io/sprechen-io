using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormTranscriptLexiconTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormTranscriptLexiconShapeTests))]
public sealed class FormTranscriptLexiconDateTimeInputVocabularyTests
{
    [Fact]
    public void Lexicon_GermanDateInputVocabulary_IsCompleteAndSelfNormalized()
    {
        var lexicon = DeserializeStrictly();

        Assert.True(
            lexicon.DateInputVocabularyByLanguage.TryGetValue("de", out var german),
            "dateInputVocabularyByLanguage must carry the German date-input vocabulary.");

        Assert.Equal(-2, german.RelativeDayOffsets["vorgestern"]);
        Assert.Equal(-1, german.RelativeDayOffsets["gestern"]);
        Assert.Equal(0, german.RelativeDayOffsets["heute"]);
        Assert.Equal(1, german.RelativeDayOffsets["morgen"]);
        Assert.Equal(2, german.RelativeDayOffsets["übermorgen"]);
        Assert.Equal(2, german.RelativeDayOffsets["uebermorgen"]);

        Assert.Equal(new[] { "am", "der", "den", "die" }, german.LeadingParticles);
        Assert.Equal(new[] { "er", "en", "e" }, german.OrdinalEndings);

        // Für jeden Tag von 1 bis 31 ist ein Stamm vorhanden; die geprüften ß-Formen haben auch ss-Varianten.
        Assert.Equal(34, german.OrdinalDayStems.Count);
        for (var day = 1; day <= 31; day++)
        {
            Assert.Contains(day, german.OrdinalDayStems.Values);
        }
        Assert.Equal(5, german.OrdinalDayStems["fünft"]);
        Assert.Equal(1, german.OrdinalDayStems["erst"]);
        Assert.Equal(20, german.OrdinalDayStems["zwanzigst"]);
        Assert.Equal(30, german.OrdinalDayStems["dreissigst"]);
        Assert.Equal(30, german.OrdinalDayStems["dreißigst"]);
        Assert.Equal(31, german.OrdinalDayStems["einunddreissigst"]);
        Assert.Equal(31, german.OrdinalDayStems["einunddreißigst"]);

        // Die Schlüssel behalten die sprachübliche Schreibweise, weil sie auch als
        // Erkennungshinweise dienen. Der Index leitet normalisierte Suchschlüssel beim
        // Laden ab; entfernte Diakritika lassen sich nicht zuverlässig zurückgewinnen.
        // Deshalb müssen die Schlüssel erst nach dieser Normalisierung eindeutig sein.
        var germanKeys = german.RelativeDayOffsets.Keys.Concat(german.OrdinalDayStems.Keys).ToArray();
        var normalizedKeys = germanKeys
            .Select(TextNormalizer.NormalizeForPhraseMatching)
            .ToArray();
        Assert.Equal(normalizedKeys.Length, normalizedKeys.Distinct(StringComparer.Ordinal).Count());

        // Partikeln und Endungen werden im normalisierten Transkript entfernt
        // und liegen deshalb bereits normalisiert vor.
        Assert.All(
            german.LeadingParticles.Concat(german.OrdinalEndings),
            key => Assert.Equal(key, TextNormalizer.NormalizeForPhraseMatching(key)));
    }

    [Fact]
    public void Lexicon_GermanTimeInputKeywords_ArePresent()
    {
        var lexicon = DeserializeStrictly();

        Assert.True(
            lexicon.TimeInputKeywordsByLanguage.TryGetValue("de", out var german),
            "timeInputKeywordsByLanguage must carry the German time-input keywords.");
        Assert.Equal("halb", german.HalfHour);
        Assert.Equal("viertel", german.Quarter);
        Assert.Equal("vor", german.Before);
        Assert.Equal("nach", german.After);
        Assert.Equal("uhr", german.ClockMarker);
    }

    [Fact]
    public void Lexicon_DateInputParticles_EnAndRomance_ArePresent()
    {
        var lexicon = DeserializeStrictly();


        Assert.True(
            lexicon.DateInputParticlesByLanguage.TryGetValue("en", out var english),
            "dateInputParticlesByLanguage must carry the English date-input fillers.");
        Assert.Equal(new[] { "the", "of", "on", "in" }, english);

        // Der gemeinsame Parser für Französisch, Spanisch und Italienisch verwendet
        // dieselbe Partikelmenge; die drei Einträge müssen deshalb übereinstimmen.
        var romanceUnion = new[]
        {
            "le", "la", "l", "el", "lo", "los", "las", "il", "i", "gli", "the", "d", "de", "del", "di", "du", "of",
        };
        foreach (var isoCode in new[] { "fr", "es", "it" })
        {
            Assert.True(
                lexicon.DateInputParticlesByLanguage.TryGetValue(isoCode, out var particles),
                $"dateInputParticlesByLanguage must carry the shared romance particle union for '{isoCode}'.");
            Assert.Equal(romanceUnion, particles);
        }

        // Deutsche Anfangspartikeln stehen stattdessen in dateInputVocabularyByLanguage.leadingParticles.
        Assert.False(lexicon.DateInputParticlesByLanguage.ContainsKey("de"));
        Assert.Equal(
            new[] { "en", "es", "fr", "it" },
            lexicon.DateInputParticlesByLanguage.Keys.OrderBy(key => key, StringComparer.Ordinal));
    }

    [Fact]
    public void Lexicon_OrdinalDays_EnAndRomance_AreCompleteAndSelfNormalized()
    {
        var lexicon = DeserializeStrictly();

        // Die englische Tabelle enthält Ordinalwörter für 1 bis 19 sowie 20 und 30.
        Assert.True(
            lexicon.OrdinalDaysByLanguage.TryGetValue("en", out var english),
            "ordinalDaysByLanguage must carry the English ordinal-day words.");
        Assert.Equal(21, english.Days.Count);
        for (var day = 1; day <= 20; day++)
        {
            Assert.Contains(day, english.Days.Values);
        }
        Assert.Contains(30, english.Days.Values);
        Assert.Equal(1, english.Days["first"]);
        Assert.Equal(8, english.Days["eighth"]);
        Assert.Equal(20, english.Days["twentieth"]);
        Assert.Equal(30, english.Days["thirtieth"]);

        // Die Ergänzungstabelle enthält Ordnungszahlwörter für die Einerstelle in zusammengesetzten Formen wie twenty first.
        Assert.Equal(9, english.CompoundOnes.Count);
        for (var ones = 1; ones <= 9; ones++)
        {
            Assert.Contains(ones, english.CompoundOnes.Values);
        }
        Assert.Equal(1, english.CompoundOnes["first"]);
        Assert.Equal(9, english.CompoundOnes["ninth"]);

        // Französisch, Spanisch und Italienisch teilen die Formen für den ersten Tag im gemeinsamen Parser.
        var firstDayUnion = new Dictionary<string, int>(StringComparer.Ordinal)
        {
            ["premier"] = 1, ["premiere"] = 1, ["primero"] = 1, ["primer"] = 1, ["primo"] = 1,
        };
        foreach (var isoCode in new[] { "fr", "es", "it" })
        {
            Assert.True(
                lexicon.OrdinalDaysByLanguage.TryGetValue(isoCode, out var romance),
                $"ordinalDaysByLanguage must carry the shared romance first-day words for '{isoCode}'.");
            Assert.Equal(firstDayUnion, romance.Days);
            Assert.Empty(romance.CompoundOnes);
        }

        // Deutsche Ordinaltage werden aus Stamm und Endung in dateInputVocabularyByLanguage zusammengesetzt.
        Assert.False(lexicon.OrdinalDaysByLanguage.ContainsKey("de"));
        Assert.Equal(
            new[] { "en", "es", "fr", "it" },
            lexicon.OrdinalDaysByLanguage.Keys.OrderBy(key => key, StringComparer.Ordinal));

        // Diese Wortschlüssel müssen bereits in ihrer normalisierten Form gespeichert sein.
        Assert.All(
            lexicon.OrdinalDaysByLanguage.Values.SelectMany(vocabulary => vocabulary.Days.Keys)
                .Concat(english.CompoundOnes.Keys)
                .Concat(lexicon.DateInputParticlesByLanguage.Values.SelectMany(particles => particles)),
            key => Assert.Equal(key, TextNormalizer.NormalizeForPhraseMatching(key)));
    }
}
