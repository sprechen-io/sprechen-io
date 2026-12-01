using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.SessionEntryTestTimeout;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

/// <summary>
/// Prüft die Sprache der Ansage und der ersten Erkennung auf jeder Stufe.
/// </summary>
[Collection(nameof(SessionEntryStrandedSpeakerTests))]
public sealed class SessionEntryStrandedSpeakerRecognitionLanguageTests
{
    [Fact]
    public void JedeFrage_WirdInDerSpracheGestellt_UmDieSieGeht()
    {
        // Jede Frage trägt den Sprachcode ihrer Zielsprache und einen nichtleeren Text.
        foreach (var isoCode in VoiceInterfaceModelCatalog.SupportedLanguages)
        {
            var question = SessionLanguageOfferPromptTextResolver
                .GetLanguageQuestionSegment(isoCode, PolitenessLevel.Formal);

            Assert.Equal(isoCode, question.IsoCode);
            Assert.False(string.IsNullOrWhiteSpace(question.Text), $"'{isoCode}' hat keine Frage");
        }
    }

    [Fact]
    public async Task DieAntwortWirdInDerSpracheErkannt_InDerGefragtWurde()
    {
        // Die erste Erkennung jeder Stufe verwendet die Sprache der gestellten Frage.
        // Skriptierte Antworten auf jeder Stufe machen deren Erkennungssprache beobachtbar.
        var harness = SessionEntryLanguageOfferTurnHarness.Create(
            enabled: true, transcripts: ["nein", "no", "non", "no", "italiano"]);

        Assert.Equal(SessionEntryOutcome.ContinueIn("it"), await harness.Turn.DecideLanguageAsync("de", Deadline()));

        Assert.Equal(
            ["de", .. VoiceInterfaceModelCatalog.SupportedLanguages.Where(iso => iso != "de")],
            harness.SpeechClient.SpeechToTextCalls.Select(call => call.LanguageCode));

        // Der innere Client erhält eine erste Erkennung je Aufnahme; Zweiterkennungen liegen separat.
        Assert.Equal(harness.SpeechClient.RecordCallCount, harness.SpeechClient.SpeechToTextCallCount);
    }
}
