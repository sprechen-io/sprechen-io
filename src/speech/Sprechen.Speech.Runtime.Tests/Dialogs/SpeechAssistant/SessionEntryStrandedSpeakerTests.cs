using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.SessionEntryTestTimeout;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

/// <summary>
/// Prüft mit skriptierten Antworten, welche Sprache der Einstieg für anderssprachige Teilnehmende auswählt.
/// </summary>
[Collection(nameof(SessionEntryStrandedSpeakerTests))]
public sealed class SessionEntryStrandedSpeakerTests
{
    [Fact]
    public async Task DerItalienerImDeutschenBrowser_ErreichtSeineSprache()
    {
        // Nach vier unbeantworteten Fragen nimmt Italiano die italienische Frage an.
        var harness = CreateItalianOffer("Italiano.");

        Assert.Equal(SessionEntryOutcome.ContinueIn("it"), await harness.Turn.DecideLanguageAsync("de", Deadline()));
        Assert.Equal(["it"], harness.Persisted);
    }

    [Fact]
    public async Task ErMussNichtsSagenKoennen_AusserSeinemEigenenJa()
    {
        // Eine italienische Bitte auf der deutschen Stufe verhindert die spätere Annahme nicht.
        var harness = CreateItalianOffer("italiano", germanAnswer: "Vorrei l'italiano.");

        Assert.Equal(SessionEntryOutcome.ContinueIn("it"), await harness.Turn.DecideLanguageAsync("de", Deadline()));
    }

    [Fact]
    public async Task EinItalienischesJaAufDieDeutscheFrage_BehaeltNichtDeutsch()
    {
        // Ein italienisches Ja nimmt die deutsche Frage nicht an; später kann Italiano Italienisch wählen.
        var harness = CreateItalianOffer("Italiano.", germanAnswer: "Sì.");

        Assert.Equal(SessionEntryOutcome.ContinueIn("it"), await harness.Turn.DecideLanguageAsync("de", Deadline()));
        Assert.Equal(["it"], harness.Persisted);
    }

    [Fact]
    public async Task EinDeutschesJaAufDieItalienischeFrage_WaehltNichtsMehr()
    {
        // Ein deutsches Ja nimmt die italienische Frage nicht an; das passende Endonym bleibt eine Alternative.
        var harness = CreateItalianOffer("ja");

        await AssertKeepsGermanAsync(harness);
    }

    [Fact]
    public async Task DasGeteilteJaAufDerItalienischenFrage_WaehltNichts()
    {
        // Auch ein akzentuiertes italienisches Ja bleibt ohne Endonym mehrdeutig und wählt hier nichts.
        var harness = CreateItalianOffer("sì");

        await AssertKeepsGermanAsync(harness);
    }

    [Fact]
    public async Task DasGeteilteJaAufDerSpanischenSprosse_TraegtDenItalienerNichtDavon()
    {
        // Sí darf Spanisch nicht auswählen; die folgende Antwort italiano wählt Italienisch.
        var harness = CreateItalianOffer("italiano", spanishAnswer: "Sí");

        Assert.Equal(SessionEntryOutcome.ContinueIn("it"), await harness.Turn.DecideLanguageAsync("de", Deadline()));
    }

    [Theory]
    // Endonym mit und ohne abschließende Interpunktion.
    [InlineData("Italiano.")]
    [InlineData("italiano")]
    // Endonym mit vorangestelltem Artikel.
    [InlineData("l'italiano")]
    public async Task DenNamenDerAngebotenenSpracheZuWiederholen_IstZustimmung(string transcript)
    {
        // Das passende, nicht verneinte Endonym gilt als Annahme der angebotenen Sprache.
        var harness = CreateItalianOffer(transcript);

        Assert.Equal(SessionEntryOutcome.ContinueIn("it"), await harness.Turn.DecideLanguageAsync("de", Deadline()));
    }

    [Fact]
    public async Task EinAbgelehnterNameImGanzenSatz_IstKeineZustimmung()
    {
        // Eine ausdrückliche Ablehnung des Endonyms verhindert die Annahme auch im ganzen Satz.
        var harness = CreateItalianOffer("non voglio italiano");

        await AssertKeepsGermanAsync(harness);
    }

    [Fact]
    public async Task DerNameEinerAnderenSprache_IstKeineZustimmung()
    {
        // Wer auf die Frage nach Italienisch mit dem Namen Französisch antwortet, stimmt nicht zu.
        // Die Prüfung muss den angebotenen Namen von anderen Sprachnamen unterscheiden.
        var harness = CreateItalianOffer("Français");

        await AssertKeepsGermanAsync(harness);
    }

    private static SessionEntryLanguageOfferTurnHarness CreateItalianOffer(
        string italianAnswer,
        string? germanAnswer = null,
        string? spanishAnswer = null)
        => SessionEntryLanguageOfferTurnHarness.Create(
            enabled: true,
            transcripts: [germanAnswer, null, null, spanishAnswer, italianAnswer]);

    private static async Task AssertKeepsGermanAsync(SessionEntryLanguageOfferTurnHarness harness)
    {
        Assert.Equal(SessionEntryOutcome.ContinueIn("de"), await harness.Turn.DecideLanguageAsync("de", Deadline()));
        Assert.Empty(harness.Persisted);
    }
}
