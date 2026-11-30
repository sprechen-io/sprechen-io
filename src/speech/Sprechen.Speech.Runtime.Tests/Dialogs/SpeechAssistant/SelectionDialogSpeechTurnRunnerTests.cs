using Moq;
using Sprechen.Speech.App.Contracts.Services;
using Sprechen.Speech.Runtime.Tests.TestDoubles;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.SelectionDialogSpeechTurnRunnerTestFactory;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(SelectionDialogSpeechTurnRunnerTestCollection))]
public sealed class SelectionDialogSpeechTurnRunnerTests
{
    [Fact]
    public async Task SpeakAsync_WhenPromptContainsItems_AppliesPauseOnlyBetweenItemSegments()
    {
        var speechClient = new ScriptedSpeechInputClient();
        var textToSpeechPlayer = new RecordingTextToSpeechPlayer();
        var runner = CreateSpeechTurnRunner(speechClient, textToSpeechPlayer);
        var prompt = SelectionDialogPrompt.FromSequence("intro", ["item-1", "item-2"], "trailing");

        var speakTask = runner.SpeakAsync(prompt, "de", new SelectionDialogInteractionSettings(1.4d, 180, false, 85, 65), CancellationToken.None);

        await speakTask;

        var callTimestamps = textToSpeechPlayer.CallTimestamps;

        Assert.Equal(4, textToSpeechPlayer.Calls.Count);
        Assert.Equal(
            ["intro", "item-1", "item-2", "trailing"],
            textToSpeechPlayer.Calls.Select(static call => call.Text).ToArray());
        Assert.All(textToSpeechPlayer.Calls, call => Assert.Equal(1.4d, call.SpeechRate));
        Assert.True(
            callTimestamps[2] - callTimestamps[1] >= TimeSpan.FromMilliseconds(120),
            "Expected a measurable pacing delay between numbered item announcements.");
    }

    [Fact]
    public async Task ListenAsync_WhenCaptureIsCancelledWithoutCallerCancellation_ReturnsRecoverableInterruptedFailure()
    {
        var speechClient = new ScriptedSpeechInputClient();
        await speechClient.Script.EnqueueRecordStepAsync(
            _ => Task.FromException<CapturedSpeechAudio>(new OperationCanceledException("Capture was interrupted.")));
        var runner = CreateSpeechTurnRunner(speechClient, new RecordingTextToSpeechPlayer());

        var result = await runner.ListenAsync("de", noInputTimeoutMs: 500, CancellationToken.None);

        Assert.Null(result.Transcript);
        Assert.Null(result.SttConfidencePercent);
        Assert.Equal("SPEECH_CAPTURE_INTERRUPTED", result.FailureCode);
        Assert.True(result.Recoverable);
        Assert.False(result.RecognizedAsEmpty);
    }

    [Fact]
    public async Task ListenAsync_WhenCallerCancels_PropagatesCancellation()
    {
        using var callerCts = new CancellationTokenSource();
        var speechClient = new ScriptedSpeechInputClient();
        await speechClient.Script.EnqueueRecordStepAsync(_ =>
        {
            callerCts.Cancel();
            return Task.FromException<CapturedSpeechAudio>(new OperationCanceledException(callerCts.Token));
        });
        var runner = CreateSpeechTurnRunner(speechClient, new RecordingTextToSpeechPlayer());

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => runner.ListenAsync("de", noInputTimeoutMs: 500, callerCts.Token));
    }

    [Fact]
    public async Task SpeakAndListenAsync_WhenBargeInCaptureIsCancelledWithoutCallerCancellation_ReturnsRecoverableInterruptedFailure()
    {
        var speechClient = new ScriptedSpeechInputClient();
        var textToSpeechPlayer = new RecordingTextToSpeechPlayer();
        await speechClient.Script.EnqueueRecordStepAsync(async _ =>
        {
            await textToSpeechPlayer.WaitForFirstCallAsync(TimeSpan.FromSeconds(1));
            throw new OperationCanceledException("Capture was interrupted.");
        });
        var runner = CreateSpeechTurnRunner(speechClient, textToSpeechPlayer);

        var result = await runner.SpeakAndListenAsync(
            SelectionDialogPrompt.FromText("prompt"),
            "de",
            new SelectionDialogInteractionSettings(1.0d, 0, true, 85, 65),
            noInputTimeoutMs: 500,
            CancellationToken.None);

        Assert.Null(result.Transcript);
        Assert.Null(result.SttConfidencePercent);
        Assert.Equal("SPEECH_CAPTURE_INTERRUPTED", result.FailureCode);
        Assert.True(result.Recoverable);
        Assert.False(result.RecognizedAsEmpty);
        Assert.Equal([SpeechCaptureMode.PromptInterruption], speechClient.RecordModes);
        Assert.Single(textToSpeechPlayer.Calls);
    }

    [Fact]
    public async Task SpeakAndListenAsync_WhenCallerCancelsBargeInCapture_ObservesPromptAndPropagatesCancellation()
    {
        using var callerCts = new CancellationTokenSource();
        var speechClient = new ScriptedSpeechInputClient();
        var promptStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var promptCompletion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var textToSpeechPlayer = new Mock<ITextToSpeechPlayer>(MockBehavior.Strict);
        textToSpeechPlayer
            .Setup(player => player.SpeakAsync("prompt", "de", 1.0d, SpokenAnnouncementKind.Prompt, It.IsAny<CancellationToken>()))
            .Callback(() => promptStarted.TrySetResult())
            .Returns(promptCompletion.Task);
        await speechClient.Script.EnqueueRecordStepAsync(async _ =>
        {
            await promptStarted.Task.WaitAsync(TimeSpan.FromSeconds(1));
            callerCts.Cancel();
            throw new OperationCanceledException(callerCts.Token);
        });
        var runner = CreateSpeechTurnRunner(speechClient, textToSpeechPlayer.Object);

        try
        {
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => runner.SpeakAndListenAsync(
                    SelectionDialogPrompt.FromText("prompt"),
                    "de",
                    new SelectionDialogInteractionSettings(1.0d, 0, true, 85, 65),
                    noInputTimeoutMs: 500,
                    callerCts.Token)
                .WaitAsync(TimeSpan.FromSeconds(1)));
        }
        finally
        {
            promptCompletion.TrySetException(new InvalidOperationException("Synthetic late prompt fault."));
        }

        textToSpeechPlayer.Verify(
            player => player.SpeakAsync("prompt", "de", 1.0d, SpokenAnnouncementKind.Prompt, It.IsAny<CancellationToken>()),
            Times.Once);
    }
}

[CollectionDefinition(nameof(SelectionDialogSpeechTurnRunnerTestCollection))]
public sealed class SelectionDialogSpeechTurnRunnerTestCollection
{
}
