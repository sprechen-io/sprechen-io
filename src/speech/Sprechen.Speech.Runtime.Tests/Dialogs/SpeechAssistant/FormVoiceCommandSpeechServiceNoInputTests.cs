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
        var messageBus = new SynchronousClientMessageBus();
        var speechClient = new ScriptedSpeechInputClient();
        for (var i = 0; i < 3; i++)
        {
            await speechClient.Script.EnqueueRecordStepAsync(_ => throw new NoSpeechDetectedException());
        }

        var tts = new RecordingTextToSpeechPlayer();
        var service = CreateNoInputService(messageBus, speechClient, tts);

        await Assert.ThrowsAsync<NoSpeechDetectedException>(() => service.CaptureTranscriptAsync(
            "Name?",
            "de",
            CreateCaptureSettings(new VoiceDialogSettings { AllowBargeIn = false, MaxRetries = 2, NoInputTimeoutMs = 500 }),
            onStartListening: static () => { },
            telemetryContext: null,
            AppRecognitionProfile.Conversational,
            keyterms: null,
            CancellationToken.None));

        // Eingespeiste Stillefehler erzeugen Hinweise vor Versuch 2 und 3; der dritte Fehler beendet das ausgeschöpfte Budget.
        var noInputCue = NoInputCapturePromptTextResolver.GetNoInputPrompt("de");
        Assert.Equal(2, tts.Calls.Count(call => call.Text == noInputCue));
    }

    [Fact]
    public async Task CaptureTranscriptSingleAttemptAsync_WhenSilent_DoesNotSpeakANoInputCue()
    {
        var messageBus = new SynchronousClientMessageBus();
        var speechClient = new ScriptedSpeechInputClient();
        await speechClient.Script.EnqueueRecordStepAsync(_ => throw new NoSpeechDetectedException());

        var tts = new RecordingTextToSpeechPlayer();
        var service = CreateNoInputService(messageBus, speechClient, tts);

        await Assert.ThrowsAsync<NoSpeechDetectedException>(() => service.CaptureTranscriptSingleAttemptAsync(
            "Name?",
            "de",
            CreateCaptureSettings(new VoiceDialogSettings { AllowBargeIn = false, MaxRetries = 2, NoInputTimeoutMs = 500 }),
            onStartListening: static () => { },
            telemetryContext: null,
            AppRecognitionProfile.Conversational,
            keyterms: null,
            CancellationToken.None));

        var noInputCue = NoInputCapturePromptTextResolver.GetNoInputPrompt("de");
        Assert.DoesNotContain(tts.Calls, call => call.Text == noInputCue);
    }

    [Fact]
    public async Task CaptureConfirmationTranscriptAsync_WhenSilent_DoesNotSpeakANoInputCue()
    {
        var messageBus = new SynchronousClientMessageBus();
        var speechClient = new ScriptedSpeechInputClient();
        await speechClient.Script.EnqueueRecordStepAsync(_ => throw new NoSpeechDetectedException());

        var tts = new RecordingTextToSpeechPlayer();
        var service = CreateNoInputService(messageBus, speechClient, tts);

        await Assert.ThrowsAsync<NoSpeechDetectedException>(() => service.CaptureConfirmationTranscriptAsync(
            "Ist das richtig?",
            "de",
            CreateCaptureSettings(new VoiceDialogSettings { AllowBargeIn = false, MaxRetries = 2, NoInputTimeoutMs = 500 }),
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
        var messageBus = new SynchronousClientMessageBus();
        var speechClient = new ScriptedSpeechInputClient();
        for (var i = 0; i < 3; i++)
        {
            await speechClient.Script.EnqueueRecordStepAsync(_ => throw new NoSpeechDetectedException());
        }

        var tts = new RecordingTextToSpeechPlayer();
        var service = CreateNoInputService(messageBus, speechClient, tts);

        var answer = await service.ConfirmYesNoAsync(
            CreateCaptureSettings(new VoiceDialogSettings { AllowBargeIn = false, MaxRetries = 2, NoInputTimeoutMs = 500 }),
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
        for (var i = 0; i < 20; i++)
        {
            await speechClient.Script.EnqueueRecordStepAsync(_ => throw new NoSpeechDetectedException());
        }

        var textToSpeechPlayer = CreateCompletedPromptPlayer("Bitte bestaetigen", "de");

        var service = CreateScriptedService(messageBus, speechClient, textToSpeechPlayer.Object);

        var result = await service.ConfirmYesNoAsync(
            CreateCaptureSettings(new VoiceDialogSettings { AllowBargeIn = false, MaxRetries = 3, NoInputTimeoutMs = 500 }),
            "Bitte bestaetigen",
            "de",
            telemetryContext: null,
            CancellationToken.None);

        Assert.Null(result);

        Assert.Equal(4, speechClient.RecordCallCount);
    }
}
