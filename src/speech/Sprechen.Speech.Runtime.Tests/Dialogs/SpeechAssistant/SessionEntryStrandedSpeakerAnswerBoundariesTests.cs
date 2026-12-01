namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

/// <summary>
/// Prüft Sprachnamen, Nichtverstehen und das Aktivierungswort als Antwort auf die Sprachfrage.
/// </summary>
[Collection(nameof(SessionEntryStrandedSpeakerTests))]
public sealed class SessionEntryStrandedSpeakerAnswerBoundariesTests
{
    [Theory]
    // Italienische Formulierungen für Nichtverstehen.
    [InlineData("Non capisco.")]
    [InlineData("Non ho capito")]
    // Auch die verkürzte Variante wird als Nichtverstehen geprüft.
    [InlineData("No capisco")]
    // Entsprechende Formulierungen in den anderen vier unterstützten Sprachen.
    [InlineData("Ich verstehe nicht")]
    [InlineData("I don't understand")]
    [InlineData("Je ne comprends pas")]
    [InlineData("No entiendo")]
    // Kurze Rückfragen ergänzen die vollständigen Nichtverstehenssätze.
    [InlineData("Scusi?")]
    [InlineData("Pardon?")]
    [InlineData("Wie bitte?")]
    public void WerSagtDassErNichtVersteht_HatNichtZugestimmt(string transcript)
    {
        // Die ergänzende Ja-Probe prüft, ob Nichtverstehen Vorrang vor einer möglichen Zustimmung hat.
        Assert.False(SessionEntryAnswerReader.AcceptsTheSessionLanguage(transcript, "de"));
        Assert.False(SessionEntryAnswerReader.AcceptsTheOfferedLanguage(transcript, "de", "en"));
        Assert.True(
            SessionEntryNotUnderstoodProbe.IsMarker(transcript),
            $"'{transcript}' steht im Modell, wirkt aber nicht");
    }

    [Fact]
    public void DiePhonetischenTruemmerDesFalschenModells_SindNichtModelliert_UndDuerfenEsNichtSein()
    {
        // No Capisko wird nicht als eigener Nichtverstehensmarker ins Lexikon aufgenommen.
        Assert.False(SessionEntryNotUnderstoodProbe.IsMarker("No Capisko."));
    }

    [Theory]
    // Das angebotene Endonym darf auch in längeren Antworten die Sprachwahl tragen.
    [InlineData("Italiano, per favore.")]
    [InlineData("Studio italiano.")]
    [InlineData("Parla italiano.")]
    [InlineData("Vorrei l'italiano.")]
    public void DerNameInEinerAntwort_IstZustimmung(string transcript)
    {
        Assert.True(SessionEntryAnswerReader.AcceptsTheOfferedLanguage(transcript, "it", "de"));
    }

    [Theory]
    // Ein ausdrücklich verneintes Endonym darf weder Wechsel noch Behalten auslösen.
    [InlineData("kein italiano")]
    [InlineData("nicht italiano")]
    [InlineData("nie italiano")]
    [InlineData("no italiano")]
    [InlineData("non italiano")]
    public void EinAbgelehnterName_IstKeineZustimmung(string transcript)
    {
        Assert.False(SessionEntryAnswerReader.AcceptsTheOfferedLanguage(transcript, "it", "de"));
        Assert.False(SessionEntryAnswerReader.AcceptsTheSessionLanguage(transcript, "it"));
    }

    [Theory]
    // Okay und Ok dürfen auch zusammen mit einem geteilten Ja keine Sprachwahl auslösen.
    [InlineData("okay", "de", "de")]
    [InlineData("ok", "de", "de")]
    [InlineData("Okay, sì.", "de", "de")]
    [InlineData("Ok, sì.", "de", "de")]
    [InlineData("Sì, okay.", "de", "de")]
    [InlineData("okay", "en", "de")]
    [InlineData("ok", "it", "de")]
    public void DasWortDasErSagenSollte_IstKeineAntwort(
        string transcript, string askedIsoCode, string sessionIsoCode)
    {
        Assert.False(
            SessionEntryAnswerReader.AcceptsTheOfferedLanguage(transcript, askedIsoCode, sessionIsoCode),
            $"'{transcript}' hat die Sprosse '{askedIsoCode}' entschieden");

        if (askedIsoCode == sessionIsoCode)
        {
            Assert.False(
                SessionEntryAnswerReader.AcceptsTheSessionLanguage(transcript, askedIsoCode),
                $"'{transcript}' hat die Sitzungssprache '{askedIsoCode}' entschieden");
        }
    }

    [Theory]
    // Das Endonym der Sitzungssprache nimmt deren erste Frage an.
    [InlineData("de", "Deutsch")]
    [InlineData("en", "English")]
    [InlineData("fr", "français")]
    [InlineData("es", "español")]
    [InlineData("it", "italiano")]
    public void DerNameDerSitzungssprache_BehaeltSie(string sessionIsoCode, string transcript)
    {
        Assert.True(SessionEntryAnswerReader.AcceptsTheSessionLanguage(transcript, sessionIsoCode));
    }
}
