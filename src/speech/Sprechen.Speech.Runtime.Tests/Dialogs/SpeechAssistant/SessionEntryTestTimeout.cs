namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class SessionEntryTestTimeout
{
    /// <summary>
    /// Begrenzt den Testlauf, wenn skriptierte Antworten fehlen.
    /// </summary>
    public static CancellationToken Deadline()
        => new CancellationTokenSource(TimeSpan.FromSeconds(30)).Token;
}
