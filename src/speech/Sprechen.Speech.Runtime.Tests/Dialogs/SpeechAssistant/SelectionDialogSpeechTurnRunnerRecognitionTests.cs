using Sprechen.Speech.App.Contracts.Services;
using Sprechen.Speech.Runtime.Tests.Services;
using Sprechen.Speech.Runtime.Tests.TestDoubles;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.SelectionDialogSpeechTurnRunnerTestFactory;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(SelectionDialogSpeechTurnRunnerTestCollection))]
public sealed class SelectionDialogSpeechTurnRunnerRecognitionTests
{
    [Fact]
    public async Task SpeakAndListenAsync_WhenRecognitionKeepsReturningEmptyTranscript_SilentlyRelistensThenReturnsNull()
    {
        // Leere Erkennungsergebnisse erlauben begrenzte weitere Aufnahme im selben Zug,
        // ohne jeweils neue Ansage und Bereitschaftston; nach der Grenze erhält der Aufrufer das leere Ergebnis.
        var speechClient = new ScriptedSpeechInputClient();
        var textToSpeechPlayer = new RecordingTextToSpeechPlayer();
        var runner = CreateSpeechTurnRunner(speechClient, textToSpeechPlayer);

        for (var i = 0; i < 3; i++)
        {
            await speechClient.Script.EnqueueRecordStepAsync(_ => Task.FromResult(new CapturedSpeechAudio(
                SpeechAudioMimeType.Pcm,
                [Array.Empty<byte>()])));
            speechClient.Script.EnqueueTranscript(string.Empty);
        }

        var result = await runner.SpeakAndListenAsync(
            SelectionDialogPrompt.FromText("prompt"),
            "de",
            new SelectionDialogInteractionSettings(1.0d, 0, false, 85, 65),
            noInputTimeoutMs: 500,
            CancellationToken.None);

        Assert.Null(result.Transcript);
        Assert.Null(result.FailureCode);
        Assert.Null(result.Recoverable);
        Assert.True(result.RecognizedAsEmpty);
        Assert.Equal(3, speechClient.SpeechToTextCallCount);
    }

    [Fact]
    public async Task ListenAsync_WhenSpeechRecognitionQueueFull_ReturnsRecoverableFailureCode()
    {
        var speechClient = new ScriptedSpeechInputClient();
        var slowClient = new SlowSpeechRecognitionClient();
        await using var worker = new SpeechRecognitionWorker(
            slowClient,
            backoff: new RecordingBackoffPolicy(maxRetries: 1),
            maxQueueDepth: 1);
        var runner = CreateSpeechTurnRunner(speechClient, speechClient, worker, new RecordingTextToSpeechPlayer());

        var firstTask = worker.EnqueueAsync(EmptyAudio(), "de", CancellationToken.None);
        await slowClient.WaitForFirstCallAsync(TimeSpan.FromSeconds(2));
        var secondTask = worker.EnqueueAsync(EmptyAudio(), "de", CancellationToken.None);
        await speechClient.Script.EnqueueRecordStepAsync(_ => Task.FromResult(EmptyAudio()));

        var result = await runner.ListenAsync("de", noInputTimeoutMs: 500, CancellationToken.None);

        Assert.Null(result.Transcript);
        Assert.Null(result.SttConfidencePercent);
        Assert.Equal(SpeechRecognitionQueueFullException.CodeValue, result.FailureCode);
        Assert.True(result.Recoverable);

        slowClient.ReleaseAll();
        await firstTask;
        await secondTask;
    }

    [Fact]
    public async Task ListenAsync_WhenSpeechRecognitionBackoffExhausted_ReturnsRecoverableFailureCode()
    {
        var speechClient = new ScriptedSpeechInputClient();
        await speechClient.Script.EnqueueRecordStepAsync(_ => Task.FromResult(EmptyAudio()));
        await using var worker = new SpeechRecognitionWorker(
            new AlwaysFailingSpeechRecognitionClient(),
            backoff: new RecordingBackoffPolicy(maxRetries: 1),
            maxQueueDepth: 1);
        var runner = CreateSpeechTurnRunner(speechClient, speechClient, worker, new RecordingTextToSpeechPlayer());

        var result = await runner.ListenAsync("de", noInputTimeoutMs: 500, CancellationToken.None);

        Assert.Null(result.Transcript);
        Assert.Null(result.SttConfidencePercent);
        Assert.Equal(SpeechRecognitionBackoffExhaustedException.CodeValue, result.FailureCode);
        Assert.True(result.Recoverable);
    }

    [Fact]
    public async Task SpeakAndListenAsync_WhenBargeInSpeechRecognitionBackoffExhausted_ReturnsRecoverableFailureCode()
    {
        var speechClient = new ScriptedSpeechInputClient();
        var textToSpeechPlayer = new RecordingTextToSpeechPlayer();
        await speechClient.Script.EnqueueRecordStepAsync(async _ =>
        {
            await textToSpeechPlayer.WaitForFirstCallAsync(TimeSpan.FromSeconds(1));
            return EmptyAudio();
        });
        await using var worker = new SpeechRecognitionWorker(
            new AlwaysFailingSpeechRecognitionClient(),
            backoff: new RecordingBackoffPolicy(maxRetries: 1),
            maxQueueDepth: 1);
        var runner = CreateSpeechTurnRunner(speechClient, speechClient, worker, textToSpeechPlayer);

        var result = await runner.SpeakAndListenAsync(
            SelectionDialogPrompt.FromText("prompt"),
            "de",
            new SelectionDialogInteractionSettings(1.0d, 0, true, 85, 65),
            noInputTimeoutMs: 500,
            CancellationToken.None);

        Assert.Null(result.Transcript);
        Assert.Null(result.SttConfidencePercent);
        Assert.Equal(SpeechRecognitionBackoffExhaustedException.CodeValue, result.FailureCode);
        Assert.True(result.Recoverable);
        Assert.Equal([SpeechCaptureMode.PromptInterruption], speechClient.RecordModes);
    }
}
