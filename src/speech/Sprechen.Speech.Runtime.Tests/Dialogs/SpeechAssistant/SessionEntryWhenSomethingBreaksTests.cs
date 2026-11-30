using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.SessionEntryTestTimeout;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

/// <summary>
/// Prüft die Fehlerbehandlung bei Aufnahme, Erkennung und Speicherung.
/// </summary>
[Collection(nameof(SessionEntryWhenSomethingBreaksTests))]
public sealed class SessionEntryWhenSomethingBreaksTests
{
    [Theory]
    [InlineData(MicrophoneAcquisitionFailureCode.PermissionDenied)]
    [InlineData(MicrophoneAcquisitionFailureCode.DeviceNotFound)]
    public async Task DauerhafterMikrofonfehler_ErreichtDieOberflaecheUndDerNaechsteStartFragtErneut(
        MicrophoneAcquisitionFailureCode failureCode)
    {
        var harness = SessionEntryLanguageOfferTurnHarness.Create(
            enabled: true,
            input: new(captureSessionFailure: failureCode));

        await Assert.ThrowsAsync<MicrophoneAcquisitionException>(() =>
            harness.Turn.DecideLanguageAsync("de", Deadline()).AsTask());
        await Assert.ThrowsAsync<MicrophoneAcquisitionException>(() =>
            harness.Turn.DecideLanguageAsync("de", Deadline()).AsTask());

        Assert.Empty(harness.Spoken);
        Assert.Empty(harness.MicrophoneEvents);
        Assert.Equal(0, harness.SpeechClient.RecordCallCount);
    }

    [Fact]
    public async Task EineAngenommeneSpracheDieNichtGespeichertWerdenKann_WirdAngesagt()
    {
        // Scheitert das Speichern, nennt die Rückmeldung die beibehaltene Sprache in der angefragten Sprache.
        var harness = SessionEntryLanguageOfferTurnHarness.Create(
            enabled: true,
            input: new([null, null, null, null, "italiano"]),
            settings: new(SavingTheLanguageFails: true));

        Assert.Equal(SessionEntryOutcome.ContinueIn("de"), await harness.Turn.DecideLanguageAsync("de", Deadline()));

        Assert.Contains(
            harness.Spoken,
            segment => segment.IsoCode == "it"
                && segment.Text == FormDialogFlowPromptTextResolver.GetKeptPrompt("it", Endonym("de")));
    }

    [Fact]
    public async Task EineAngenommeneSpracheDieDerSpeicherNichtUebernimmt_WirdAngesagt()
    {
        // Dieselbe Lage, anderer Weg: Der Speicher wirft nicht, gibt aber etwas Unbrauchbares
        // zurück. Der Speicher bestimmt die tatsächlich geschriebene Sprache.
        var harness = SessionEntryLanguageOfferTurnHarness.Create(
            enabled: true,
            input: new([null, null, null, null, "italiano"]),
            settings: new(PersistedIsoCodeOverride: " "));

        Assert.Equal(SessionEntryOutcome.ContinueIn("de"), await harness.Turn.DecideLanguageAsync("de", Deadline()));

        Assert.Contains(
            harness.Spoken,
            segment => segment.IsoCode == "it"
                && segment.Text == FormDialogFlowPromptTextResolver.GetKeptPrompt("it", Endonym("de")));
    }

    [Fact]
    public async Task EinFehlschlagBeimMerker_LaesstDieSitzungTrotzdemStarten()
    {
        // Ein fehlgeschlagener Marker verkürzt keine aktuelle Sitzung; er führt beim nächsten Einstieg zum längeren Fenster und darf den Start nicht verhindern.
        var harness = SessionEntryLanguageOfferTurnHarness.Create(
            enabled: true,
            input: new(["Deutsch"]),
            settings: new(SavingTheMarkerFails: true));

        Assert.Equal(SessionEntryOutcome.ContinueIn("de"), await harness.Turn.DecideLanguageAsync("de", Deadline()));
    }

    [Fact]
    public async Task EineSprosseDieWirft_WirdAufIhrerSprosseAufgefangen()
    {
        // Auch nach einem Erkennungsfehler auf der letzten Stufe wird die beibehaltene Sprache angesagt.
        var harness = SessionEntryLanguageOfferTurnHarness.Create(
            enabled: true,
            input: new(
                SessionEntryLanguageOfferTurnHarness.SilenceOnEveryRung(),
                recogniserFailsOnRung: VoiceInterfaceModelCatalog.SupportedLanguages.Count));

        Assert.Equal(SessionEntryOutcome.ContinueIn("de"), await harness.Turn.DecideLanguageAsync("de", Deadline()));

        Assert.Equal(
            FormDialogFlowPromptTextResolver.GetKeptPrompt("de", Endonym("de")),
            harness.Spoken[^1].Text);
    }

    private static string Endonym(string isoCode)
        => VoiceInterfaceLanguageCatalog.CreateDefault().GetEndonym(LanguageCode.ParseIso6391(isoCode));
}
