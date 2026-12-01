using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.SessionEntryTestTimeout;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

/// <summary>
/// Prüft, welche Sprache nach der Speicherung einer Auswahl in der Sitzung gilt.
/// </summary>
[Collection(nameof(SessionEntryLanguageOfferTurnTests))]
public sealed class SessionEntryLanguageOfferStorageTests
{
    [Fact]
    public async Task AcceptingAForeignLanguage_ChangesTheSession_AndStoresIt()
    {
        // Der italienische Eigenname nimmt das letzte Angebot an und wählt Italienisch.
        var harness = SessionEntryLanguageOfferTurnHarness.Create(
            enabled: true, transcripts: [null, null, null, null, "italiano"]);

        var result = await harness.Turn.DecideLanguageAsync("de", Deadline());

        Assert.Equal(SessionEntryOutcome.ContinueIn("it"), result);

        // Die Auswahl muss gespeichert werden, damit der nächste Start sie nicht wieder durch die frühere Sprache ersetzt.
        Assert.Equal(["it"], harness.Persisted);
    }

    [Fact]
    public async Task ThePersistedLanguageIsWhatTheSessionContinuesIn_EvenWhenTheStoreDisagrees()
    {
        // Die Speicherantwort bestimmt die tatsächlich gespeicherte Sprache. Ist sie
        // unbrauchbar, bleibt die Sitzung bei ihrer bisherigen Sprache.
        var harness = SessionEntryLanguageOfferTurnHarness.Create(
            enabled: true,
            input: new([null, null, null, null, "italiano"]),
            settings: new(PersistedIsoCodeOverride: " "));

        Assert.Equal(SessionEntryOutcome.ContinueIn("de"), await harness.Turn.DecideLanguageAsync("de", Deadline()));
    }
}
