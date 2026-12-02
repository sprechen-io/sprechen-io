using Sprechen.Mda.Contracts.V1.Catalog;
using AppRecognitionProfile = Sprechen.Speech.App.Contracts.Services.RecognitionProfile;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandSpeechServiceFixture;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandSpeechServiceTestCollection))]
public sealed class FormVoiceCommandSpeechServiceNoInputTests
{
    [Fact]
    public async Task CaptureTranscriptAsync_WhenSilent_SpeaksANoInputCuePerElapsedWindow()
    {
        var (service, tts) = await ArrangeNoInputServiceAsync(silentAttempts: 3);

        await Assert.ThrowsAsync<NoSpeechDetectedException>(() => service.CaptureTranscriptAsync(
                new FormValueCaptureRequest
                {
                    Prompt = "Name?",
                    IsoCode = "de",
                    CaptureSettings = CreateSilentCaptureSettings(),
                    OnStartListening = static () => { },
                    TelemetryContext = null,
                    RecognitionProfile = AppRecognitionProfile.Conversational,
                    Keyterms = null
                },
                CancellationToken.None));

        // Eingespeiste Stillefehler erzeugen Hinweise vor Versuch 2 und 3; der dritte Fehler beendet das ausgeschöpfte Budget.
        var noInputCue = NoInputCapturePromptTextResolver.GetNoInputPrompt("de");
        Assert.Equal(2, tts.Calls.Count(call => call.Text == noInputCue));
    }

    [Fact]
    public async Task CaptureTranscriptSingleAttemptAsync_WhenSilent_DoesNotSpeakANoInputCue()
    {
        var (service, tts) = await ArrangeNoInputServiceAsync(silentAttempts: 1);

        await Assert.ThrowsAsync<NoSpeechDetectedException>(() => service.CaptureTranscriptSingleAttemptAsync(
                new FormValueCaptureRequest
                {
                    Prompt = "Name?",
                    IsoCode = "de",
                    CaptureSettings = CreateSilentCaptureSettings(),
                    OnStartListening = static () => { },
                    TelemetryContext = null,
                    RecognitionProfile = AppRecognitionProfile.Conversational,
                    Keyterms = null
                },
                CancellationToken.None));

        var noInputCue = NoInputCapturePromptTextResolver.GetNoInputPrompt("de");
        Assert.DoesNotContain(tts.Calls, call => call.Text == noInputCue);
    }

    [Fact]
    public async Task CaptureConfirmationTranscriptAsync_WhenSilent_DoesNotSpeakANoInputCue()
    {
        var (service, tts) = await ArrangeNoInputServiceAsync(silentAttempts: 1);

        await Assert.ThrowsAsync<NoSpeechDetectedException>(() => service.CaptureConfirmationTranscriptAsync(
            "Ist das richtig?",
            "de",
            CreateSilentCaptureSettings(),
            onStartListening: static () => { },
            telemetryContext: null,
            keyterms: null,
            CancellationToken.None));

        var noInputCue = NoInputCapturePromptTextResolver.GetNoInputPrompt("de");
        Assert.DoesNotContain(tts.Calls, call => call.Text == noInputCue);
    }

    [Fact]
    public async Task ConfirmYesNoAsync_WhenSilent_DoesNotAddANoInputCue_RepromptsEachWindowInstead()
    {
        var (service, tts) = await ArrangeNoInputServiceAsync(silentAttempts: 3);

        var answer = await service.ConfirmYesNoAsync(
            CreateSilentCaptureSettings(),
            "Confirm",
            "de",
            telemetryContext: null,
            CancellationToken.None);

        // Die Bestätigungsschleife gibt ihre eigene Rückfrage aus; ein zusätzlicher Beobachterhinweis würde sie verdoppeln.
        Assert.Null(answer);
        var noInputCue = NoInputCapturePromptTextResolver.GetNoInputPrompt("de");
        Assert.DoesNotContain(tts.Calls, call => call.Text == noInputCue);
        Assert.Equal(3, tts.Calls.Count(call => call.Text == "Confirm"));
    }

    [Fact]
    public async Task ConfirmYesNoAsync_WhenUserIsSilent_ConsumesExactlyBudgetCaptureAttempts_WithoutMultiplying()
    {
        var messageBus = new SynchronousClientMessageBus();
        var speechClient = new ScriptedSpeechInputClient();

        // 20 vorbereitete Stillefehler machen verschachtelte Wiederholungsschleifen zählbar.
        // MaxRetries 3 erlaubt vier Versuche, nicht vier mal vier.
        await EnqueueSilentAttemptsAsync(speechClient, 20);

        var textToSpeechPlayer = CreateCompletedPromptPlayer("Bitte bestaetigen", "de");

        var service = CreateScriptedService(messageBus, speechClient, textToSpeechPlayer.Object);

        var result = await service.ConfirmYesNoAsync(
            CreateSilentCaptureSettings(maxRetries: 3),
            "Bitte bestaetigen",
            "de",
            telemetryContext: null,
            CancellationToken.None);

        Assert.Null(result);

        Assert.Equal(4, speechClient.RecordCallCount);
    }

    private static FormVoiceCommandCaptureSettings CreateSilentCaptureSettings(int maxRetries = 2)
        => CreateCaptureSettings(new VoiceDialogSettings
        {
            AllowBargeIn = false,
            MaxRetries = maxRetries,
            NoInputTimeoutMs = 500
        });

    private static async Task<(IFormVoiceCommandSpeechService Service, RecordingTextToSpeechPlayer TextToSpeech)>
        ArrangeNoInputServiceAsync(int silentAttempts)
    {
        var messageBus = new SynchronousClientMessageBus();
        var speechClient = new ScriptedSpeechInputClient();
        await EnqueueSilentAttemptsAsync(speechClient, silentAttempts);

        var tts = new RecordingTextToSpeechPlayer();
        return (CreateNoInputService(messageBus, speechClient, tts), tts);
    }

    private static async Task EnqueueSilentAttemptsAsync(ScriptedSpeechInputClient speechClient, int count)
    {
        for (var i = 0; i < count; i++)
        {
            await speechClient.Script.EnqueueRecordStepAsync(_ => throw new NoSpeechDetectedException());
        }
    }
}
