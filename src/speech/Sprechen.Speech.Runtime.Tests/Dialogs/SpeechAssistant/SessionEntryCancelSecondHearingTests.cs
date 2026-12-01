using Microsoft.Extensions.Logging;
using Sprechen.VoiceAssistant.Orchestration.Dialogs.SpeechAssistant.Logging;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.SessionEntryTestTimeout;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

/// <summary>
/// Prüft, wann Abbruchwörter in einem zweiten Erkennungsdurchlauf gelesen werden.
/// </summary>
[Collection(nameof(SessionEntryCancelTests))]
public sealed class SessionEntryCancelSecondHearingTests
{
    // Nach unbekanntem Ergebnis einer fremdsprachigen Stufe wird dieselbe Aufnahme
    // in der Sitzungssprache auf Abbruch geprüft. Beide Ergebnisse sind vorgegeben;
    // geprüft werden Weiterleitung, Abbruchwort-Hinweise und protokollierte Herkunft, keine Erkennungsqualität.
    [Fact]
    public async Task DecideLanguageAsync_WhenTheFirstTranscriptHidesTheCancelWord_TheSecondRecognitionCancels()
    {
        var harness = SessionEntryLanguageOfferTurnHarness.Create(
            enabled: true,
            transcripts: ["nein", "kartoffelsalat"]);
        harness.Recognition.EnqueueSecondHearing("abbrechen");

        var outcome = await harness.Turn.DecideLanguageAsync("de", Deadline());

        Assert.Equal(SessionEntryOutcome.CancelledByTheParticipant("de"), outcome);
        Assert.Empty(harness.Persisted);
        Assert.Empty(harness.MarkedAsHeard);

        Assert.Equal(["de"], harness.Recognition.SecondHearingLanguages);
        var secondHearingKeyterms = Assert.Single(harness.Recognition.SecondHearingKeyterms);
        Assert.Equal(["abbrechen", "beenden"], secondHearingKeyterms!.Terms);

        var cancelledEntry = Assert.Single(
            harness.Logged.Entries,
            entry => entry.EventId.Id == OrchestrationLogEvents.SessionEntryCancelled.Id);
        Assert.Equal("en", cancelledEntry.Values["RungIsoCode"]);
        Assert.Equal("foreignRungSecondHearing", cancelledEntry.Values["ReadShape"]);
    }

    // Ein bereits im ersten Transkript enthaltenes vollständiges Abbruchwort erspart den zweiten Erkennungsdurchlauf.
    [Fact]
    public async Task DecideLanguageAsync_WhenTheCancelWordArrivesIntactOnAForeignRung_NoSecondHearingIsNeeded()
    {
        var harness = SessionEntryLanguageOfferTurnHarness.Create(
            enabled: true,
            transcripts: ["nein", "abbrechen"]);

        var outcome = await harness.Turn.DecideLanguageAsync("de", Deadline());

        Assert.Equal(SessionEntryOutcome.CancelledByTheParticipant("de"), outcome);
        Assert.Empty(harness.Recognition.SecondHearingLanguages);
    }

    // Stille darf keinen zusätzlichen Erkennungsdurchlauf für Abbruchwörter anfordern.
    [Fact]
    public async Task DecideLanguageAsync_WhenEveryRungIsSilent_NoSecondHearingRuns()
    {
        var harness = SessionEntryLanguageOfferTurnHarness.Create(
            enabled: true,
            transcripts: SessionEntryLanguageOfferTurnHarness.SilenceOnEveryRung());

        var outcome = await harness.Turn.DecideLanguageAsync("de", Deadline());

        Assert.Equal(SessionEntryOutcome.ContinueIn("de"), outcome);
        Assert.Empty(harness.Recognition.SecondHearingLanguages);
    }

    // Eine angenommene Sprachwahl beendet die Entscheidung, bevor ein weiterer Abbruchdurchlauf nötig wäre.
    [Fact]
    public async Task DecideLanguageAsync_WhenAForeignRungIsAccepted_NoSecondHearingRuns()
    {
        var harness = SessionEntryLanguageOfferTurnHarness.Create(
            enabled: true,
            transcripts: ["nein", "yes"]);

        var outcome = await harness.Turn.DecideLanguageAsync("de", Deadline());

        Assert.Equal(SessionEntryOutcome.ContinueIn("en"), outcome);
        Assert.Empty(harness.Recognition.SecondHearingLanguages);
    }

    // Die erste Frage verwendet schon die Sitzungssprache; ihr Transkript wird daher ohne Zweiterkennung auf Abbruch geprüft.
    [Fact]
    public async Task DecideLanguageAsync_WhenTheKeepRungCancels_NoSecondHearingRuns()
    {
        var harness = SessionEntryLanguageOfferTurnHarness.Create(enabled: true, transcripts: ["abbrechen"]);

        var outcome = await harness.Turn.DecideLanguageAsync("de", Deadline());

        Assert.True(outcome.Cancelled);
        Assert.Empty(harness.Recognition.SecondHearingLanguages);
    }

    // Eine nicht ausführbare Zweiterkennung ist technische Nichtverfügbarkeit, keine
    // Teilnehmerstille. Wiederholte QueueFullException bleiben auf diesen Pfad beschränkt;
    // der Ablauf muss die Warnung melden und weitere Sprachangebote zulassen.
    [Fact]
    public async Task DecideLanguageAsync_WhenTheCancelReadCannotRun_LogsUnavailabilityAndAdvances()
    {
        var harness = SessionEntryLanguageOfferTurnHarness.Create(
            enabled: true,
            transcripts: ["nein", "kartoffelsalat", null, null, null]);
        for (var i = 0; i < 8; i++)
        {
            harness.Recognition.EnqueueSecondHearingException(new SpeechRecognitionQueueFullException(1));
        }

        var outcome = await harness.Turn.DecideLanguageAsync("de", Deadline());

        Assert.Equal(SessionEntryOutcome.ContinueIn("de"), outcome);
        Assert.False(outcome.Cancelled);
        Assert.Contains(
            harness.Logged.Entries,
            entry => entry.Level == LogLevel.Warning
                && entry.EventId.Id == OrchestrationLogEvents.SessionEntryLanguageDecisionUnavailable.Id);

        Assert.Equal(5, harness.SpeechClient.RecordCallCount);
        Assert.Equal(
            FormDialogFlowPromptTextResolver.GetKeptPrompt("de", "Deutsch"),
            harness.Spoken[^1].Text);
    }
}
