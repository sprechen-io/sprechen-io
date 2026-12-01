using Microsoft.Extensions.Logging;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.VoiceAssistant.Orchestration.Dialogs.SpeechAssistant.Logging;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.SessionEntryTestTimeout;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

/// <summary>
/// Prüft die Abbruchwörter und ihre Auswertung auf der ersten Stufe.
/// </summary>
[Collection(nameof(SessionEntryCancelTests))]
public sealed class SessionEntryCancelTests
{
    // Die modellierten Abbruchwörter der Sitzungssprache beenden den Einstieg ohne zusätzliche Sprachwahl oder Einstiegsmarker.
    [Theory]
    [InlineData("de", "abbrechen")]
    [InlineData("de", "beenden")]
    [InlineData("de", "Abbrechen.")]
    public async Task DecideLanguageAsync_WhenTheKeepRungHearsACancelWord_ReportsCancelledAndStoresNothing(
        string isoCode,
        string cancelTranscript)
    {
        var harness = SessionEntryLanguageOfferTurnHarness.Create(enabled: true, transcripts: [cancelTranscript]);

        var outcome = await harness.Turn.DecideLanguageAsync(isoCode, Deadline());

        Assert.Equal(SessionEntryOutcome.CancelledByTheParticipant(isoCode), outcome);
        Assert.True(outcome.Cancelled);
        Assert.Empty(harness.Persisted);
        Assert.Empty(harness.MarkedAsHeard);
    }

    [Theory]
    [InlineData("cancel")]
    [InlineData("quit")]
    public async Task DecideLanguageAsync_WhenAnEnglishSessionHearsItsCancelWord_ReportsCancelled(
        string cancelTranscript)
    {
        var harness = SessionEntryLanguageOfferTurnHarness.Create(enabled: true, transcripts: [cancelTranscript]);

        var outcome = await harness.Turn.DecideLanguageAsync("en", Deadline());

        Assert.Equal(SessionEntryOutcome.CancelledByTheParticipant("en"), outcome);
        Assert.Empty(harness.Persisted);
        Assert.Empty(harness.MarkedAsHeard);
    }

    // Ein Abbruchwort innerhalb einer längeren Äußerung bleibt eine Nichtantwort und wird nicht als einzelnes Kommando herausgelöst.
    [Fact]
    public async Task DecideLanguageAsync_WhenTheCancelWordIsEmbeddedInASentence_DoesNotCancel()
    {
        var harness = SessionEntryLanguageOfferTurnHarness.Create(
            enabled: true,
            transcripts: ["ich moechte abbrechen", null, null, null, null]);

        var outcome = await harness.Turn.DecideLanguageAsync("de", Deadline());

        Assert.False(outcome.Cancelled);
        Assert.Equal(SessionEntryOutcome.ContinueIn("de"), outcome);
    }

    // Ablehnung und Nichtverstehen brechen nicht ab; die übrigen vorbereiteten stillen Sprachangebote folgen.
    [Theory]
    [InlineData("nein")]
    [InlineData("wie bitte")]
    public async Task DecideLanguageAsync_WhenTheAnswerIsNoOrNonComprehension_DoesNotCancel(string answer)
    {
        var harness = SessionEntryLanguageOfferTurnHarness.Create(
            enabled: true,
            transcripts: [answer, null, null, null, null]);

        var outcome = await harness.Turn.DecideLanguageAsync("de", Deadline());

        Assert.False(outcome.Cancelled);
        Assert.Equal(SessionEntryOutcome.ContinueIn("de"), outcome);
    }

    // Ein wirksamer Abbruch erhält ein Information-Ereignis statt einer Warnung über
    // fehlende Sprachentscheidung. Stufe und Erkennungsweg machen seine Herkunft nachvollziehbar.
    [Fact]
    public async Task DecideLanguageAsync_WhenTheCancelIsHonored_LogsInformationUnderItsOwnEvent()
    {
        var harness = SessionEntryLanguageOfferTurnHarness.Create(enabled: true, transcripts: ["abbrechen"]);

        var outcome = await harness.Turn.DecideLanguageAsync("de", Deadline());

        Assert.True(outcome.Cancelled);
        var cancelledEntry = Assert.Single(
            harness.Logged.Entries,
            entry => entry.EventId.Id == OrchestrationLogEvents.SessionEntryCancelled.Id);
        Assert.Equal(LogLevel.Information, cancelledEntry.Level);
        Assert.Equal("de", cancelledEntry.Values["RungIsoCode"]);
        Assert.Equal("keepRungTranscript", cancelledEntry.Values["ReadShape"]);
        Assert.DoesNotContain(
            harness.Logged.Entries,
            entry => entry.EventId.Id == OrchestrationLogEvents.SessionEntryLanguageDecisionUnavailable.Id);
    }

    // Prüft die kanonischen Abbruchwörter der fünf aufgeführten Sprachen in beiden Höflichkeitsformen.
    [Theory]
    [InlineData("de", "abbrechen", "beenden")]
    [InlineData("en", "cancel", "quit")]
    [InlineData("fr", "annuler", "arreter")]
    [InlineData("es", "cancelar", "salir")]
    [InlineData("it", "annulla", "esci")]
    public void TheEntryReadsTheCanonicalCancelVocabulary_InEveryLanguageAndPolitenessForm(
        string isoCode,
        string first,
        string second)
    {
        var vocabulary = new Sprechen.VoiceAssistant.Services.VoiceCommandCatalogCancelVocabulary();

        Assert.Equal([first, second], vocabulary.GetCancelUtterances(isoCode, PolitenessLevel.Formal));
        Assert.Equal([first, second], vocabulary.GetCancelUtterances(isoCode, PolitenessLevel.Informal));
    }
}
