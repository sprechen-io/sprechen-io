using System.Globalization;
using Sprechen.Speech.TextNormalization;

namespace Sprechen.VoiceAssistant.InputParsing.Dialogs.SpeechAssistant;

internal static class FormSpokenDateInput
{
    // Nur ausgeschriebene deutsche und englische Jahre auf dieses Fenster begrenzen.
    // Vierstellige Ziffernjahre werden davon unabhängig gelesen.
    private const int MinSpelledYear = 1900;
    private const int MaxSpelledYear = 2100;

    internal static List<string> Tokenize(string transcript, IReadOnlySet<string> particles)
    {
        var normalized = TextNormalizer.NormalizeForPhraseMatching(transcript);
        if (string.IsNullOrWhiteSpace(normalized))
        {
            return [];
        }

        return normalized
            .Split(' ', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Where(token => !particles.Contains(token))
            .ToList();
    }

    internal static bool TryParseDigitOrOrdinalDay(
        string token, IReadOnlyDictionary<string, int> ordinals, out int day)
        => int.TryParse(token, NumberStyles.None, CultureInfo.InvariantCulture, out day)
            || ordinals.TryGetValue(token, out day);

    internal static bool TryParseNumericYear(string token, out int year)
    {
        year = 0;
        return token.Length == 4
            && int.TryParse(token, NumberStyles.None, CultureInfo.InvariantCulture, out year);
    }

    internal static bool IsPlausibleSpelledYear(int year)
        => year is >= MinSpelledYear and <= MaxSpelledYear;
}
