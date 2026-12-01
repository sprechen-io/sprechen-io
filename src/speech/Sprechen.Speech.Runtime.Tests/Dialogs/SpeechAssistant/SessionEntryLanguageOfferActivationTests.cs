using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.SessionEntryTestTimeout;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

/// <summary>
/// Prüft, ob die Einstiegsfrage in dieser Sitzung gestellt wird.
/// </summary>
[Collection(nameof(SessionEntryLanguageOfferTurnTests))]
public sealed class SessionEntryLanguageOfferActivationTests
{
    [Fact]
    public async Task SwitchedOff_SaysNothingAtAll_AndKeepsTheResolvedLanguage()
    {
        var harness = SessionEntryLanguageOfferTurnHarness.Create(enabled: false);

        var result = await harness.Turn.DecideLanguageAsync("de", Deadline());

        Assert.Equal(SessionEntryOutcome.ContinueIn("de"), result);
        Assert.Empty(harness.Spoken);
        Assert.Empty(harness.Persisted);
    }

    [Fact]
    public async Task TheDecision_IsPutOncePerSession()
    {
        // Nach abgeschlossenem Einstieg darf dieselbe Instanz bei erneutem Aufruf nicht nochmals fragen.
        var harness = SessionEntryLanguageOfferTurnHarness.Create(enabled: true, transcripts: ["Deutsch"]);

        Assert.Equal(SessionEntryOutcome.ContinueIn("de"), await harness.Turn.DecideLanguageAsync("de", Deadline()));
        Assert.Equal(SessionEntryOutcome.ContinueIn("de"), await harness.Turn.DecideLanguageAsync("de", Deadline()));
        Assert.Equal(1, harness.SpeechClient.RecordCallCount);
    }
}
