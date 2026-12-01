using System.Globalization;

namespace Sprechen.VoiceAssistant.InputParsing.Dialogs.SpeechAssistant;

internal static class FormSpokenDateValue
{
    internal static FormTranscriptParseOutcome FromParts(int day, int month, int year)
    {
        if (month is < 1 or > 12 || day < 1 || day > DateTime.DaysInMonth(year, month))
        {
            return FormTranscriptParseOutcome.Failed(
                new FormTranscriptParseFailure(FormTranscriptParseFailureCategory.InvalidCalendarDate));
        }

        return FromDate(new DateOnly(year, month, day));
    }

    internal static FormTranscriptParseOutcome FromDate(DateOnly date)
        => FormTranscriptParseOutcome.Succeeded(date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
}
