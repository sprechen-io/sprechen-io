using System.Collections;
using System.Reflection;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

/// <summary>
/// Prüft ausgewählte Datums-, Zeit- und Zahlwortparser auf statische Sammlungsfelder.
/// Die Parser deklarieren keine eigenen Felder für die Jahresgrenzen. Geprüft wird
/// auch der gemeinsame Bereich für ausgeschriebene Jahre.
/// Andere Formen doppelten Vokabulars oder doppelter Grenzwerte erfasst dies nicht.
/// </summary>
public sealed class FormTemporalParserLexiconAlignmentTests
{
    [Theory]
    [InlineData(typeof(FormSpokenDateParser))]
    [InlineData(typeof(FormEnglishSpokenDateParser))]
    [InlineData(typeof(FormRomanceSpokenDateParser))]
    [InlineData(typeof(FormSpokenTimeParser))]
    [InlineData(typeof(FormSpokenNumberWordParser))]
    public void TemporalParsers_HaveNoHandWrittenVocabularyTables(Type parserType)
    {
        // Erfasst statische IEnumerable-Felder außer string. Einzelne Zeichenketten
        // und andere Speicherformen werden durch diese Prüfung nicht untersucht.
        var vocabularyFields = parserType
            .GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
            .Where(field => field.FieldType != typeof(string) && typeof(IEnumerable).IsAssignableFrom(field.FieldType))
            .Select(field => $"{field.FieldType.Name} {field.Name}")
            .ToList();

        Assert.True(
            vocabularyFields.Count == 0,
            $"{parserType.Name} must not carry hand-written vocabulary tables; found: {string.Join(", ", vocabularyFields)}.");
    }

    [Theory]
    [InlineData(typeof(FormSpokenDateParser))]
    [InlineData(typeof(FormEnglishSpokenDateParser))]
    [InlineData(typeof(FormTemporalTranscriptParser))]
    public void SpelledYearRangeConstants_AreNotDuplicatedInTheParsers(Type parserType)
    {
        Assert.Null(parserType.GetField("MinSpelledYear", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic));
        Assert.Null(parserType.GetField("MaxSpelledYear", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic));
    }

    [Theory]
    [InlineData(1899, false)]
    [InlineData(1900, true)]
    [InlineData(2100, true)]
    [InlineData(2101, false)]
    public void SpelledYearRange_IsIndependentOfFourDigitYears(int year, bool plausible)
    {
        Assert.Equal(plausible, FormSpokenDateInput.IsPlausibleSpelledYear(year));

        Assert.True(FormSpokenDateInput.TryParseNumericYear(
            year.ToString(System.Globalization.CultureInfo.InvariantCulture), out var numericYear));
        Assert.Equal(year, numericYear);
    }
}
