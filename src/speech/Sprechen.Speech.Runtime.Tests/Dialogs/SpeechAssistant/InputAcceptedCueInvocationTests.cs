using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Sprechen.Speech.Runtime.Tests.TestDoubles;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.InputAcceptedCueTestData;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

public sealed class InputAcceptedCueInvocationTests
{
    [Fact]
    public async Task SelectionListening_WhenSpeechCaptured_PlaysInputAcceptedCueOnce()
    {
        var indicator = CreateRecordingIndicatorSpy();
        var speechClient = new ScriptedSpeechInputClient();
        await speechClient.Script.EnqueueRecordStepAsync(_ => Task.FromResult(Utterance()));
        speechClient.Script.EnqueueTranscript("eins");
        var turn = CreateListeningTurn(indicator.Object, speechClient);

        var result = await turn.ListenAsync("de", noInputTimeoutMs: 500, CancellationToken.None);

        Assert.Equal("eins", result.Transcript);
        indicator.Verify(i => i.PlayInputAcceptedCueAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task SelectionListening_WhenNoSpeech_DoesNotPlayInputAcceptedCue()
    {
        var indicator = CreateRecordingIndicatorSpy();
        var speechClient = new ScriptedSpeechInputClient();
        await speechClient.Script.EnqueueRecordStepAsync(_ => throw new NoSpeechDetectedException());
        var turn = CreateListeningTurn(indicator.Object, speechClient);

        var result = await turn.ListenAsync("de", noInputTimeoutMs: 500, CancellationToken.None);

        Assert.Null(result.Transcript);
        indicator.Verify(i => i.PlayInputAcceptedCueAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task SelectionConfirm_RunsInShortConfirmationMode_AndDelegatesLookBackToCaptureLayer()
    {
        // Die Bestätigung übergibt ShortConfirmation ohne eigenen Startcursor; die Cursorwahl bleibt bei der Aufnahmeschicht.
        var indicator = CreateRecordingIndicatorSpy();
        var speechClient = new ScriptedSpeechInputClient();
        speechClient.Script.LiveCaptureCursor = new SampleCursor(7);
        await speechClient.Script.EnqueueRecordStepAsync(_ => Task.FromResult(Utterance()));
        speechClient.Script.EnqueueTranscript("ja");
        var turn = CreateListeningTurn(indicator.Object, speechClient);

        var result = await turn.ListenAsync(
            "de",
            noInputTimeoutMs: 500,
            CancellationToken.None,
            captureMode: SpeechCaptureMode.ShortConfirmation);

        Assert.Equal("ja", result.Transcript);
        Assert.Contains(SpeechCaptureMode.ShortConfirmation, speechClient.RecordModes);
        Assert.Empty(speechClient.StartCursors);
    }

    [Fact]
    public async Task SelectionListening_FieldValueTurn_DoesNotSnapshotCallSiteCursor()
    {
        // Auch Listening überlässt die Startcursorwahl der Aufnahmeschicht.
        var indicator = CreateRecordingIndicatorSpy();
        var speechClient = new ScriptedSpeechInputClient();
        speechClient.Script.LiveCaptureCursor = new SampleCursor(7);
        await speechClient.Script.EnqueueRecordStepAsync(_ => Task.FromResult(Utterance()));
        speechClient.Script.EnqueueTranscript("eins");
        var turn = CreateListeningTurn(indicator.Object, speechClient);

        var result = await turn.ListenAsync("de", noInputTimeoutMs: 500, CancellationToken.None);

        Assert.Equal("eins", result.Transcript);
        Assert.Empty(speechClient.StartCursors);
    }

    private static SelectionDialogListeningTurn CreateListeningTurn(
        ISpeechCaptureRecordingIndicator indicator,
        ScriptedSpeechInputClient speechClient)
    {
        var transcriber = new SelectionDialogSpeechTranscriber(new SpeechRecognitionWorker(speechClient));
        var failureMapper = new SelectionDialogRecoverableSpeechFailureMapper(NullLogger.Instance);
        return new SelectionDialogListeningTurn(
            indicator,
            speechClient,
            transcriber,
            failureMapper,
            NullLogger.Instance);
    }

    [Fact]
    public async Task SelectionBargeIn_WhenSpeechCaptured_PlaysInputAcceptedCueOnce()
    {
        var indicator = CreateRecordingIndicatorSpy();
        var speechClient = new ScriptedSpeechInputClient();
        await speechClient.Script.EnqueueRecordStepAsync(_ => Task.FromResult(Utterance()));
        speechClient.Script.EnqueueTranscript("zwei");
        var turn = CreateBargeInTurn(indicator.Object, speechClient);

        var result = await turn.SpeakAndListenAsync(
            SelectionDialogPrompt.FromText("prompt"),
            "de",
            new SelectionDialogInteractionSettings(1.0d, 0, true, 85, 65),
            noInputTimeoutMs: 500,
            CancellationToken.None);

        Assert.Equal("zwei", result.Transcript);
        indicator.Verify(i => i.PlayInputAcceptedCueAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task SelectionBargeIn_WhenNoSpeech_DoesNotPlayInputAcceptedCue()
    {
        var indicator = CreateRecordingIndicatorSpy();
        var speechClient = new ScriptedSpeechInputClient();
        await speechClient.Script.EnqueueRecordStepAsync(_ => throw new NoSpeechDetectedException());
        var turn = CreateBargeInTurn(indicator.Object, speechClient);

        var result = await turn.SpeakAndListenAsync(
            SelectionDialogPrompt.FromText("prompt"),
            "de",
            new SelectionDialogInteractionSettings(1.0d, 0, true, 85, 65),
            noInputTimeoutMs: 500,
            CancellationToken.None);

        Assert.Null(result.Transcript);
        indicator.Verify(i => i.PlayInputAcceptedCueAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    private static SelectionDialogBargeInTurn CreateBargeInTurn(
        ISpeechCaptureRecordingIndicator indicator,
        ScriptedSpeechInputClient speechClient)
    {
        var transcriber = new SelectionDialogSpeechTranscriber(new SpeechRecognitionWorker(speechClient));
        var failureMapper = new SelectionDialogRecoverableSpeechFailureMapper(NullLogger.Instance);
        var promptSpeaker = new SelectionDialogPromptSpeaker(new RecordingTextToSpeechPlayer(), NullLogger.Instance);
        return new SelectionDialogBargeInTurn(
            indicator,
            speechClient,
            promptSpeaker,
            transcriber,
            failureMapper,
            NullLogger.Instance);
    }
}
