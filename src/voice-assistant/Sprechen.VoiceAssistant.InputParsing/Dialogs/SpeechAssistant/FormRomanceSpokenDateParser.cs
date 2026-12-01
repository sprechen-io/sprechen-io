using System.Globalization;

namespace Sprechen.VoiceAssistant.InputParsing.Dialogs.SpeechAssistant;

/// <summary>
/// Interpretiert französische, spanische und italienische Datumsangaben mit Monatsnamen
/// in der Reihenfolge Tag, Monat und optional Jahr. Nach Entfernen modellierter Partikel
/// sind Zifferntage oder Ordinalwörter sowie vierstellige Ziffernjahre zulässig.
/// Ohne Jahr gilt das bereitgestellte aktuelle Jahr. Nicht erkannte Formen liefern null.
/// Ungültige Monatstage werden bei gültigem Jahr als InvalidCalendarDate gemeldet.
/// </summary>
internal sealed class FormRomanceSpokenDateParser
{
    private readonly Func<DateOnly> _todayProvider;
    private readonly FormSpokenMonthNameIndex _monthNames;
    private readonly IReadOnlySet<string> _dateInputParticles;
    private readonly IReadOnlyDictionary<string, int> _firstDayWords;

    public FormRomanceSpokenDateParser(
        Func<DateOnly> todayProvider,
        CultureInfo culture,
        IReadOnlySet<string> dateInputParticles,
        FormOrdinalDayVocabulary ordinalDays)
    {
        _todayProvider = todayProvider ?? throw new ArgumentNullException(nameof(todayProvider));
        ArgumentNullException.ThrowIfNull(culture);
        ArgumentNullException.ThrowIfNull(dateInputParticles);
        ArgumentNullException.ThrowIfNull(ordinalDays);
        _monthNames = new FormSpokenMonthNameIndex(culture);
        _dateInputParticles = dateInputParticles;
        _firstDayWords = ordinalDays.Days;
    }

    public FormTranscriptParseOutcome? Parse(string transcript)
    {
        var tokens = FormSpokenDateInput.Tokenize(transcript, _dateInputParticles);

        // Genau „Tag Monat“ oder „Tag Monat Jahr“ erwarten. Andere Formen
        // bleiben der anschließenden Kulturprüfung überlassen.
        if (tokens.Count is < 2 or > 3)
        {
            return null;
        }

        if (!FormSpokenDateInput.TryParseDigitOrOrdinalDay(tokens[0], _firstDayWords, out var day))
        {
            return null;
        }

        if (!_monthNames.TryGetMonth(tokens[1], out var month))
        {
            return null;
        }

        var year = _todayProvider().Year;
        if (tokens.Count == 3)
        {
            if (!FormSpokenDateInput.TryParseNumericYear(tokens[2], out year))
            {
                return null;
            }
        }

        return FormSpokenDateValue.FromParts(day, month, year);
    }
}
