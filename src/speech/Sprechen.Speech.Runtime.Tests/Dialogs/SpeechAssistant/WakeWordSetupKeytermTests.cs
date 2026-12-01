using Sprechen.Speech.App.Contracts.Services;
using Sprechen.Speech.TestDoubles;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.InputAcceptedCueTestData;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

public sealed class WakeWordSetupKeytermTests
{
    [Fact]
    public async Task YesNoTurn_HearsYesAndNo_AndNothingElse()
    {
        var (interactor, speechClient) = await CreateInteractorAsync("ja");

        var answer = await interactor.PromptYesNoAsync("Ist das richtig?", "de", 1, CancellationToken.None);

        Assert.True(answer);
        var call = Assert.Single(speechClient.SpeechToTextCalls);
        Assert.NotNull(call.Keyterms);
        Assert.Equal(KeytermComposition.WithoutServerBase, call.Keyterms!.Composition);
        Assert.Contains("ja", call.Keyterms.Terms);
        Assert.Contains("nein", call.Keyterms.Terms);

        // Die Ja/Nein-Frage soll keinen allgemeinen Befehlswortschatz erhalten.
        Assert.DoesNotContain("weiter", call.Keyterms.Terms);
        Assert.DoesNotContain("abbrechen", call.Keyterms.Terms);
    }

    [Fact]
    public async Task DictationTurn_AsksForNoBiasAtAll()
    {
        var (interactor, speechClient) = await CreateInteractorAsync("hallo computer");

        await interactor.PromptSpeechToTextAsync("Sagen Sie Ihr Weckwort", "de", CancellationToken.None);

        // Bei frei gewählten Aktivierungswörtern wird kein Wortschatz vorgegeben.
        // WithoutServerBase schließt auch die serverseitigen Grundbegriffe aus;
        // eine leere Begriffsliste allein legt diese Zusammensetzung nicht fest.
        var call = Assert.Single(speechClient.SpeechToTextCalls);
        Assert.NotNull(call.Keyterms);
        Assert.Empty(call.Keyterms!.Terms);
        Assert.Equal(KeytermComposition.WithoutServerBase, call.Keyterms.Composition);
    }

    private static async Task<(WakeWordSetupSpeechInteractor Interactor, ScriptedSpeechInputClient SpeechClient)>
        CreateInteractorAsync(string transcript)
    {
        var speechClient = new ScriptedSpeechInputClient();
        await speechClient.Script.EnqueueRecordStepAsync(_ => Task.FromResult(CreateKeytermUtterance()));
        speechClient.Script.EnqueueTranscript(transcript);
        var interactor = CreateWakeSetupInteractor(speechClient, CreateRecordingIndicatorSpy().Object);
        return (interactor, speechClient);
    }

    private static CapturedSpeechAudio CreateKeytermUtterance()
        => new(SpeechAudioMimeType.Pcm, [new byte[] { 0x1 }]);
}
