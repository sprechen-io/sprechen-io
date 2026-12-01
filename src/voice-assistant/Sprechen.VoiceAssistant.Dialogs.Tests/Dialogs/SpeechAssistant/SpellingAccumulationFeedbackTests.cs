using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.SpellingAccumulationScenario;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.SpellingCaptureScript;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

/// <summary>
/// Prüft Rückmeldungen zum Buchstabieren, zu Stille und zu Erkennungsausfällen.
/// </summary>
[Collection(nameof(SpellingAccumulationStrategyTests))]
public sealed class SpellingAccumulationFeedbackTests
{
    [Fact]
    public async Task AfterEachBlock_WhenSpellOutAllowed_ReadsBackPhonetically()
    {
        var capture = new SpellingCaptureScript(("Anton", 90), Silence, Silence);

        await RunAsync(capture);

        Assert.Contains(capture.Spoken, line => line.Contains("PHON[a]", StringComparison.Ordinal));
    }

    [Fact]
    public async Task AfterEachBlock_WhenSpellOutForbidden_SuppressesCharactersWithoutSpeaking()
    {
        var capture = new SpellingCaptureScript(("Anton", 90), Silence, Silence);

        await RunAsync(capture, spellOutAllowed: false);

        Assert.DoesNotContain(capture.Spoken, line => line.Contains("PHON[", StringComparison.Ordinal));
    }

    [Fact]
    public async Task RecognizerNeverRecovers_TheRealSpellingStrategySpeaksTheTruthfulSentence()
    {
        // Der echte Buchstabierablauf muss bei wiederholtem simuliertem Erkennungsausfall
        // den Fehlertext für die Sitzungssprache anfordern.
        var capture = new SpellingCaptureScript(
            ("Martha", 90),
            ("Anton", 90),
            RecognizerFault,
            RecognizerFault,
            RecognizerFault,
            RecognizerFault,
            RecognizerFault);

        var result = await RunAsync(capture);

        // Der unvollständige Wert wird nicht als erfasstes Ergebnis zurückgegeben.
        Assert.False(result.HasCapturedTranscript);
        Assert.Contains(
            RecoverableCapturePromptTextResolver.GetRecognizerUnavailablePrompt("de", PolitenessLevel.Formal),
            capture.Spoken);
    }

    // Nach der Nachfrage bei Stille soll die nächste Aufnahme nur das Hörsignal anfordern,
    // ohne denselben Aufnahmetext erneut anzufordern.
    [Fact]
    public async Task AfterSilenceRePrompt_NextCapture_SpeaksNoCapturePrompt()
    {
        var capture = new SpellingCaptureScript(("Anton", 90), ("Berta", 90), Silence, Silence);

        await RunAsync(capture);

        Assert.Equal(3, capture.Presentations.Count);
        Assert.NotEqual(SpeechCapturePromptPresentation.ListeningCueOnly, capture.Presentations[0]);
        Assert.NotEqual(SpeechCapturePromptPresentation.ListeningCueOnly, capture.Presentations[1]);
        Assert.Equal(SpeechCapturePromptPresentation.ListeningCueOnly, capture.Presentations[2]);
    }

    // Bei unterdrücktem Buchstabenvorlesen bleibt die Aufforderung ohne Zeicheninhalt.
    // Sie wird hier nach dem Block und nach der ersten stillen Aufnahme angefordert.
    [Fact]
    public async Task AfterProtectedBlock_SpeaksContentFreeDonePrompt()
    {
        var capture = new SpellingCaptureScript(("Anton", 90), Silence, Silence);

        await RunAsync(capture, spellOutAllowed: false);

        Assert.DoesNotContain(capture.Spoken, line => line.Contains("PHON[", StringComparison.Ordinal));
        Assert.Equal(2, capture.Spoken.Count(line => line == "Sagen Sie die nächsten Buchstaben, oder fertig."));
        Assert.DoesNotContain(capture.Spoken, line => line.Contains("zurück", StringComparison.Ordinal));
    }
}
