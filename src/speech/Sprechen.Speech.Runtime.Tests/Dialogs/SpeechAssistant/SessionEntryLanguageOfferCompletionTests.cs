using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.SessionEntryTestTimeout;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

/// <summary>
/// Prüft lokalisierte Fragen sowie Abschlussansagen und Einstiegsmarker.
/// </summary>
[Collection(nameof(SessionEntryWhenSomethingBreaksTests))]
public sealed class SessionEntryLanguageOfferCompletionTests
{
    [Fact]
    public async Task EineUnbeantworteteLeiter_SagtWoDieSitzungGelandetIst()
    {
        // Nach einer unbeantworteten Leiter benennt die Abschlussansage die beibehaltene Sprache.
        var harness = SessionEntryLanguageOfferTurnHarness.Create(
            enabled: true, transcripts: SessionEntryLanguageOfferTurnHarness.SilenceOnEveryRung());

        Assert.Equal(SessionEntryOutcome.ContinueIn("de"), await harness.Turn.DecideLanguageAsync("de", Deadline()));

        Assert.Equal(
            FormDialogFlowPromptTextResolver.GetKeptPrompt("de", Endonym("de")),
            harness.Spoken[^1].Text);
    }

    [Fact]
    public async Task EineBeantworteteLeiter_SagtNichtsWeiter()
    {
        // Eine angenommene erste Frage braucht keine zusätzliche Ansage zur unveränderten Sprache.
        var harness = SessionEntryLanguageOfferTurnHarness.Create(enabled: true, transcripts: ["Deutsch"]);

        await harness.Turn.DecideLanguageAsync("de", Deadline());

        Assert.Single(harness.Spoken);
    }

    [Fact]
    public async Task EineUnbeantworteteLeiter_HaeltNichtsFest()
    {
        // Ohne Annahme bleibt der Merker leer, damit die nächste Sitzung das Erstkontaktfenster erhält.
        var harness = SessionEntryLanguageOfferTurnHarness.Create(
            enabled: true, transcripts: SessionEntryLanguageOfferTurnHarness.SilenceOnEveryRung());

        await harness.Turn.DecideLanguageAsync("de", Deadline());

        Assert.Empty(harness.MarkedAsHeard);
    }

    [Fact]
    public async Task EineBeantworteteLeiter_HaeltFest()
    {
        var harness = SessionEntryLanguageOfferTurnHarness.Create(enabled: true, transcripts: ["Deutsch"]);

        await harness.Turn.DecideLanguageAsync("de", Deadline());

        Assert.Equal(["de"], harness.MarkedAsHeard);
    }

    [Fact]
    public async Task EineAngenommeneFremdeSprache_WirdInIhrSelbstAngesagt()
    {
        // Nach einem angenommenen Wechsel benennt ein Satz in der neuen Sprache das Ergebnis.
        var harness = SessionEntryLanguageOfferTurnHarness.Create(
            enabled: true, transcripts: [null, null, null, null, "italiano"]);

        Assert.Equal(SessionEntryOutcome.ContinueIn("it"), await harness.Turn.DecideLanguageAsync("de", Deadline()));

        var spoken = harness.Spoken[^1];
        Assert.Equal("it", spoken.IsoCode);
        Assert.Equal(
            SessionLanguageOfferPromptTextResolver.GetAcceptedSegment("it", PolitenessLevel.Formal).Text,
            spoken.Text);
    }

    [Fact]
    public async Task EineBehalteneSprache_BekommtDieseAnsageNicht()
    {
        // Die Annahme der bisherigen Sprache fügt keinen entsprechenden Wechselsatz hinzu.
        var harness = SessionEntryLanguageOfferTurnHarness.Create(enabled: true, transcripts: ["Deutsch"]);

        await harness.Turn.DecideLanguageAsync("de", Deadline());

        Assert.Single(harness.Spoken);
    }

    [Theory]
    [InlineData("de")]
    [InlineData("en")]
    [InlineData("fr")]
    [InlineData("es")]
    [InlineData("it")]
    public void JedeUnterstuetzteSprache_HatIhreBeidenFragen(string isoCode)
    {
        // Für jede aufgeführte Sprache müssen Behalten- und Wechsel-Frage einen Text im richtigen Sprachcode liefern.
        foreach (var segment in new[]
                 {
                     SessionLanguageOfferPromptTextResolver.GetKeepQuestionSegment(isoCode, PolitenessLevel.Formal),
                     SessionLanguageOfferPromptTextResolver.GetLanguageQuestionSegment(isoCode, PolitenessLevel.Formal),
                 })
        {
            Assert.Equal(isoCode, segment.IsoCode);
            Assert.False(string.IsNullOrWhiteSpace(segment.Text));
        }
    }

    private static string Endonym(string isoCode)
        => VoiceInterfaceLanguageCatalog.CreateDefault().GetEndonym(LanguageCode.ParseIso6391(isoCode));
}
