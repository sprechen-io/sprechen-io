using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Sprechen.Speech.App.Contracts.Services;
using Sprechen.Speech.Runtime.Tests.TestDoubles;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.SelectionDialogSpeechTurnRunnerTestFactory;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(SelectionDialogSpeechTurnRunnerTestCollection))]
public sealed class SelectionDialogSpeechTurnRunnerCaptureTests
{
    [Fact]
    public async Task SpeakAndListenAsync_WhenBargeInEnabled_UsesPromptInterruptionMode()
    {
        var speechClient = new ScriptedSpeechInputClient();
        var textToSpeechPlayer = new RecordingTextToSpeechPlayer();
        var runner = CreateSpeechTurnRunner(speechClient, textToSpeechPlayer);

        await speechClient.Script.EnqueueRecordStepAsync(async _ =>
        {
            await textToSpeechPlayer.WaitForFirstCallAsync(TimeSpan.FromSeconds(1));
            return new CapturedSpeechAudio(SpeechAudioMimeType.Pcm, [Array.Empty<byte>()]);
        });
        speechClient.Script.EnqueueTranscript("eins");

        var result = await runner.SpeakAndListenAsync(
            SelectionDialogPrompt.FromText("prompt"),
            "de",
            new SelectionDialogInteractionSettings(1.0d, 0, true, 85, 65),
            noInputTimeoutMs: 500,
            CancellationToken.None);

        Assert.Equal("eins", result.Transcript);
        Assert.Null(result.SttConfidencePercent);
        Assert.Null(result.FailureCode);
        Assert.Null(result.Recoverable);
        Assert.Equal([SpeechCaptureMode.PromptInterruption], speechClient.RecordModes);
        Assert.Equal(1, speechClient.RecordCallCount);
        Assert.Equal(1, speechClient.SpeechToTextCallCount);
        Assert.All(textToSpeechPlayer.Calls, call => Assert.Equal(1.0d, call.SpeechRate));
    }

    [Fact]
    public async Task SpeakAndListenAsync_WhenBargeInDisabled_UsesListeningMode()
    {
        var speechClient = new ScriptedSpeechInputClient();
        var textToSpeechPlayer = new RecordingTextToSpeechPlayer();
        var runner = CreateSpeechTurnRunner(speechClient, textToSpeechPlayer);

        await speechClient.Script.EnqueueRecordStepAsync(_ => Task.FromResult(new CapturedSpeechAudio(
            SpeechAudioMimeType.Pcm,
            [Array.Empty<byte>()])));
        speechClient.Script.EnqueueTranscript("zwei");

        var result = await runner.SpeakAndListenAsync(
            SelectionDialogPrompt.FromSequence("intro", ["item-1", "item-2"]),
            "de",
            new SelectionDialogInteractionSettings(1.0d, 0, false, 85, 65),
            noInputTimeoutMs: 500,
            CancellationToken.None);

        Assert.Equal("zwei", result.Transcript);
        Assert.Null(result.SttConfidencePercent);
        Assert.Null(result.FailureCode);
        Assert.Null(result.Recoverable);
        Assert.Equal([SpeechCaptureMode.Listening], speechClient.RecordModes);
        Assert.Equal(
            ["intro", "item-1", "item-2"],
            textToSpeechPlayer.Calls.Select(static call => call.Text).ToArray());
        Assert.All(textToSpeechPlayer.Calls, call => Assert.Equal(1.0d, call.SpeechRate));
    }

    [Fact]
    public async Task SpeakAndListenAsync_WhenBargeInDisabledWithShortConfirmationRequested_UsesShortConfirmationMode()
    {
        // Eine Ja/Nein-Antwort nach einer Ansage muss ShortConfirmation bis zum modusbewussten Aufnahmeclient weitergeben.
        var speechClient = new ScriptedSpeechInputClient();
        var textToSpeechPlayer = new RecordingTextToSpeechPlayer();
        var runner = CreateSpeechTurnRunner(speechClient, textToSpeechPlayer);

        await speechClient.Script.EnqueueRecordStepAsync(_ => Task.FromResult(new CapturedSpeechAudio(
            SpeechAudioMimeType.Pcm,
            [Array.Empty<byte>()])));
        speechClient.Script.EnqueueTranscript("ja");

        var result = await runner.SpeakAndListenAsync(
            SelectionDialogPrompt.FromText("Ist das richtig?"),
            "de",
            new SelectionDialogInteractionSettings(1.0d, 0, false, 85, 65),
            noInputTimeoutMs: 500,
            CancellationToken.None,
            keyterms: null,
            SpeechCaptureMode.ShortConfirmation);

        Assert.Equal("ja", result.Transcript);
        Assert.Equal([SpeechCaptureMode.ShortConfirmation], speechClient.RecordModes);
    }

    [Fact]
    public async Task SpeakAndListenAsync_WhenBargeInDisabledWithNonModeAwareCapture_UsesBaseListeningPath()
    {
        var utterance = new CapturedSpeechAudio(SpeechAudioMimeType.Pcm, [Array.Empty<byte>()]);
        var captureClient = new Mock<ISpeechCaptureClient>(MockBehavior.Strict);
        var recognitionClient = new Mock<ISpeechRecognitionClient>(MockBehavior.Strict);
        var textToSpeechPlayer = new RecordingTextToSpeechPlayer();
        var runner = CreateSpeechTurnRunner(captureClient.Object, recognitionClient.Object, textToSpeechPlayer);

        captureClient
            .Setup(client => client.RecordAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(utterance);
        recognitionClient
            .Setup(client => client.SpeechToTextAsync(utterance, "de", It.IsAny<RecognitionProfile>(), It.IsAny<CancellationToken>(), It.IsAny<SpeechKeyterms?>()))
            .ReturnsAsync(new SpeechTranscript("zwei", 96));

        var result = await runner.SpeakAndListenAsync(
            SelectionDialogPrompt.FromSequence("intro", ["item-1", "item-2"]),
            "de",
            new SelectionDialogInteractionSettings(1.0d, 0, false, 85, 65),
            noInputTimeoutMs: 500,
            CancellationToken.None);

        Assert.Equal("zwei", result.Transcript);
        Assert.Equal(96, result.SttConfidencePercent);
        Assert.Null(result.FailureCode);
        Assert.Null(result.Recoverable);
        captureClient.Verify(client => client.RecordAsync(It.IsAny<CancellationToken>()), Times.Once);
        recognitionClient.Verify(client => client.SpeechToTextAsync(utterance, "de", It.IsAny<RecognitionProfile>(), It.IsAny<CancellationToken>(), It.IsAny<SpeechKeyterms?>()), Times.Once);
        captureClient.VerifyNoOtherCalls();
        recognitionClient.VerifyNoOtherCalls();
        Assert.Equal(
            ["intro", "item-1", "item-2"],
            textToSpeechPlayer.Calls.Select(static call => call.Text).ToArray());
    }

    [Fact]
    public void Constructor_WhenModeAwareCaptureClientIsNull_Throws()
    {
        var exception = Assert.Throws<ArgumentNullException>(() =>
            new SelectionDialogSpeechTurnRunner(
                new SynchronousClientMessageBus().Signals,
                Mock.Of<ISpeechCaptureClient>(),
                null!,
                new SpeechRecognitionWorker(Mock.Of<ISpeechRecognitionClient>()),
                new RecordingTextToSpeechPlayer(),
                NullLogger<SelectionDialogSpeechTurnRunner>.Instance));

        Assert.Equal("modeAwareSpeechCaptureClient", exception.ParamName);
    }

    [Fact]
    public async Task ListenAsync_WhenShortConfirmationModeRequested_RecordsViaModeAwareClientWithShortConfirmation()
    {
        // Die Bestätigungsphase muss ShortConfirmation an den Aufnahmeclient weiterreichen.
        var speechClient = new ScriptedSpeechInputClient();
        var textToSpeechPlayer = new RecordingTextToSpeechPlayer();
        var runner = CreateSpeechTurnRunner(speechClient, textToSpeechPlayer);
        await speechClient.Script.EnqueueRecordStepAsync(_ => Task.FromResult(EmptyAudio()));
        speechClient.Script.EnqueueTranscript("ja");

        var result = await runner.ListenAsync(
            "de",
            noInputTimeoutMs: 500,
            CancellationToken.None,
            keyterms: null,
            SpeechCaptureMode.ShortConfirmation);

        Assert.Equal("ja", result.Transcript);
        Assert.Equal([SpeechCaptureMode.ShortConfirmation], speechClient.RecordModes);
    }

    [Fact]
    public async Task ListenAsync_WhenDefaultMode_RoutesListeningThroughModeAwareClientWithOnsetAwareTimeout()
    {
        // Listening erhält die konfigurierte Anfangsstillefrist in der Aufnahmeschicht, keine Zeitgrenze um die ganze Aufnahme.
        var speechClient = new ScriptedSpeechInputClient();
        var textToSpeechPlayer = new RecordingTextToSpeechPlayer();
        var runner = CreateSpeechTurnRunner(speechClient, textToSpeechPlayer);
        await speechClient.Script.EnqueueRecordStepAsync(_ => Task.FromResult(EmptyAudio()));
        speechClient.Script.EnqueueTranscript("eins");

        var result = await runner.ListenAsync("de", noInputTimeoutMs: 500, CancellationToken.None);

        Assert.Equal("eins", result.Transcript);
        Assert.Equal([SpeechCaptureMode.Listening], speechClient.RecordModes);
        Assert.Equal([(TimeSpan?)TimeSpan.FromMilliseconds(500)], speechClient.InitialSilenceTimeouts);
    }

    [Fact]
    public async Task ListenAsync_WhenConfirmationUtteranceOutlastsNoInputDeadline_IsNotCancelledAsNoInput()
    {
        // Die simulierte laufende Aufnahme überdauert die Anfangsstillefrist.
        // Eine zusätzliche Zeitgrenze um den ganzen Versuch würde sie fälschlich vor dem Ergebnis abbrechen.
        var speechClient = new ScriptedSpeechInputClient();
        var textToSpeechPlayer = new RecordingTextToSpeechPlayer();
        var runner = CreateSpeechTurnRunner(speechClient, textToSpeechPlayer);
        var releaseCapture = new TaskCompletionSource();
        await speechClient.Script.EnqueueRecordStepAsync(async ct =>
        {
            await releaseCapture.Task.WaitAsync(ct).ConfigureAwait(false);
            return EmptyAudio();
        });
        speechClient.Script.EnqueueTranscript("ja");

        var listenTask = runner.ListenAsync(
            "de",
            noInputTimeoutMs: 100,
            CancellationToken.None,
            keyterms: null,
            SpeechCaptureMode.ShortConfirmation);

        await Task.Delay(400);
        releaseCapture.SetResult();
        var result = await listenTask;

        Assert.Equal("ja", result.Transcript);
        Assert.Equal([SpeechCaptureMode.ShortConfirmation], speechClient.RecordModes);
        Assert.Equal([(TimeSpan?)TimeSpan.FromMilliseconds(100)], speechClient.InitialSilenceTimeouts);
    }

    [Fact]
    public async Task SpeakAndListenAsync_WhenBargeInUtteranceOutlastsNoInputDeadline_IsNotCancelledAsNoInput()
    {
        // Auch bei Dazwischensprechen muss eine bereits laufende Äußerung die Anfangsstillefrist überdauern können; diese wird an die Aufnahmeschicht weitergegeben.
        var speechClient = new ScriptedSpeechInputClient();
        var textToSpeechPlayer = new RecordingTextToSpeechPlayer();
        var runner = CreateSpeechTurnRunner(speechClient, textToSpeechPlayer);
        var releaseCapture = new TaskCompletionSource();
        await speechClient.Script.EnqueueRecordStepAsync(async ct =>
        {
            await releaseCapture.Task.WaitAsync(ct).ConfigureAwait(false);
            return EmptyAudio();
        });
        speechClient.Script.EnqueueTranscript("eins");

        var listenTask = runner.SpeakAndListenAsync(
            SelectionDialogPrompt.FromText("prompt"),
            "de",
            new SelectionDialogInteractionSettings(1.0d, 0, true, 85, 65),
            noInputTimeoutMs: 100,
            CancellationToken.None);

        await Task.Delay(400);
        releaseCapture.SetResult();
        var result = await listenTask;

        Assert.Equal("eins", result.Transcript);
        Assert.Equal([SpeechCaptureMode.PromptInterruption], speechClient.RecordModes);
        Assert.Equal([(TimeSpan?)TimeSpan.FromMilliseconds(100)], speechClient.InitialSilenceTimeouts);
    }
}
