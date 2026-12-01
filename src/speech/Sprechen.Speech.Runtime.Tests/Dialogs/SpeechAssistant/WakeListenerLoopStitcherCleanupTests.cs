using Moq;
using Sprechen.Mda.Contracts.V1.VoiceInterfaces;
using Sprechen.Speech.Runtime.Tests.TestDoubles;

using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.LexicalWakeListenerTestContext;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.WakeListenerLoopTestFixture;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(WakeListenerLoopStitcherCleanupTestCollection))]
public sealed class WakeListenerLoopStitcherCleanupTests
{
    private static async Task RunUntilCancellationAsync(WakeListenerEffectTestRun run, Func<bool> waitCondition)
    {
        using var cts = new CancellationTokenSource();
        var executeTask = run.StartListening(cts.Token);

        await WaitUntilAsync(waitCondition);

        cts.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => executeTask);
    }

    [Fact]
    public async Task ExecuteAsync_WhenCancelledAfterStartedStitch_FollowUpRunDoesNotReusePriorCarry()
    {
        var wakeWordProvider = CreateTwoCycleWakeWordProvider(maxInterCyclePauseMs: 1500);

        var firstSpeechClient = await ScriptRecordingsUntilCancelledAsync([1], blockedSample: 9);
        firstSpeechClient.Script.EnqueueTranscript("Okay", confidencePercent: 80);

        var firstRun = new WakeListenerEffectTestRun(firstSpeechClient, wakeWordProvider, new NoOpEarconPlayer());

        await RunUntilCancellationAsync(firstRun, () => firstSpeechClient.RecordCallCount >= 2);

        Assert.DoesNotContain(firstRun.DispatchedEvents, @event => @event is SpeechAssistantWakeWordDetectedEvent);

        var secondSpeechClient = await ScriptRecordingsUntilCancelledAsync([2], blockedSample: 3);
        secondSpeechClient.Script.EnqueueTranscript("Hilfe", confidencePercent: 94);

        var secondEarconPlayer = new RecordingEarconPlayer();
        var secondRun = new WakeListenerEffectTestRun(secondSpeechClient, wakeWordProvider, secondEarconPlayer);

        await RunUntilCancellationAsync(secondRun, () => secondSpeechClient.RecordCallCount >= 2);

        Assert.DoesNotContain(secondRun.DispatchedEvents, @event => @event is SpeechAssistantWakeWordDetectedEvent);
        Assert.Single(secondRun.DispatchedEvents.OfType<SpeechAssistantWakeWordMissedEvent>());
        Assert.Equal(EarconId.WakeWordNotRecognized, Assert.Single(secondEarconPlayer.PlayedEarcons));
    }

    [Fact]
    public async Task ExecuteAsync_WhenWakeMissEarconThrowsAfterNoOp_ThirdCycleDoesNotReuseStartedCarry()
    {
        var wakeWordProvider = CreateTwoCycleWakeWordProvider(maxInterCyclePauseMs: 1500);
        var speechClient = await ScriptRecordingsUntilCancelledAsync([1, 2, 3], blockedSample: 4);
        speechClient.Script.EnqueueTranscript("Okay", confidencePercent: 80);
        speechClient.Script.EnqueueTranscript("Thema", confidencePercent: 41);
        speechClient.Script.EnqueueTranscript("Hilfe", confidencePercent: 94);

        var playAttempt = 0;
        var earconPlayer = new Mock<IEarconPlayer>(MockBehavior.Strict);
        earconPlayer
            .Setup(player => player.PlayAsync(EarconId.WakeWordNotRecognized, It.IsAny<CancellationToken>()))
            .Returns<EarconId, CancellationToken>((_, _) =>
            {
                playAttempt++;
                return playAttempt == 1
                    ? ValueTask.FromException(new InvalidOperationException("boom"))
                    : ValueTask.CompletedTask;
            });

        var run = new WakeListenerEffectTestRun(speechClient, wakeWordProvider, earconPlayer.Object);

        await RunUntilCancellationAsync(run, () => speechClient.RecordCallCount >= 4);

        Assert.DoesNotContain(run.DispatchedEvents, @event => @event is SpeechAssistantWakeWordDetectedEvent);
        var missEvents = run.DispatchedEvents.OfType<SpeechAssistantWakeWordMissedEvent>().ToArray();
        Assert.Equal(2, missEvents.Length);
        Assert.Contains(
            run.Trace.Entries,
            entry => entry.Scope == SpeechAssistantTraceScope.PostWakeWordRecovery
                && entry.Message == "wake stitch noop transcriptLen=5");
        Assert.Contains(
            run.Trace.Entries,
            entry => entry.Scope == SpeechAssistantTraceScope.WakeWordEffect
                && entry.Level == SpeechAssistantTraceLevel.Warning
                && entry.Message == "Wake-word miss earcon playback failed; continuing listener loop.");
    }
}

[Collection(nameof(WakeListenerLoopStitcherCleanupTestCollection))]
public sealed class WakeListenerLoopMissEarconPlaybackTests
{
    [Fact]
    public async Task ExecuteAsync_WhenWakeMissEarconPlaybackIsPending_DoesNotArmNextActivationListeningUntilPlaybackCompletes()
    {
        var speechClient = await ScriptRecordingsUntilCancelledAsync([1], blockedSample: 2);
        speechClient.Script.EnqueueTranscript("Thema", confidencePercent: 38);

        var wakeWordProvider = new FixedWakeWordProvider(["Okay"], EarconId.WakeWordNotRecognized);
        var playbackStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releasePlayback = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var earconPlayer = new Mock<IEarconPlayer>(MockBehavior.Strict);
        earconPlayer
            .Setup(player => player.PlayAsync(EarconId.WakeWordNotRecognized, It.IsAny<CancellationToken>()))
            .Returns<EarconId, CancellationToken>(async (_, cancellationToken) =>
            {
                playbackStarted.TrySetResult();
                await releasePlayback.Task.WaitAsync(cancellationToken);
            });

        var run = new WakeListenerEffectTestRun(speechClient, wakeWordProvider, earconPlayer.Object);

        using var cts = new CancellationTokenSource();
        var executeTask = run.StartListening(cts.Token);

        await playbackStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Equal(1, speechClient.RecordCallCount);
        Assert.Equal([SpeechCaptureMode.ActivationListening], speechClient.RecordModes);

        releasePlayback.TrySetResult();
        await WaitUntilAsync(() => speechClient.RecordCallCount >= 2);

        cts.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => executeTask);

        Assert.Single(run.DispatchedEvents.OfType<SpeechAssistantWakeWordMissedEvent>());
        Assert.Contains(
            run.Trace.Entries,
            entry => entry.Scope == SpeechAssistantTraceScope.WakeWordEffect
                && entry.Message == "Wake-word transcription did not match the modeled inventory. confidence=38");
    }
}

internal static class WakeListenerLoopTestFixture
{
    internal static FixedWakeWordProvider CreateTwoCycleWakeWordProvider(int maxInterCyclePauseMs)
    {
        var window = new WakeUtteranceWindow
        {
            MaxInterCyclePauseMs = maxInterCyclePauseMs,
            MaxCarriedCycles = 1,
            PrefixOnlyFirstCycleAccepted = true
        };
        return new FixedWakeWordProvider(["okay hilfe"], EarconId.WakeWordNotRecognized, window);
    }

    internal static async Task<ScriptedSpeechInputClient> ScriptRecordingsUntilCancelledAsync(
        byte[] completedSamples,
        byte blockedSample)
    {
        var speechClient = new ScriptedSpeechInputClient();
        foreach (var sample in completedSamples)
        {
            await speechClient.Script.EnqueueRecordStepAsync(_ => Task.FromResult(CreatePcmAudio(sample)));
        }

        await speechClient.Script.EnqueueRecordStepAsync(async ct =>
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, ct);
            return CreatePcmAudio(blockedSample);
        });
        return speechClient;
    }

    internal static async Task WaitUntilAsync(Func<bool> condition)
    {
        ArgumentNullException.ThrowIfNull(condition);

        var deadline = DateTimeOffset.UtcNow + TimeSpan.FromSeconds(5);
        while (!condition())
        {
            if (DateTimeOffset.UtcNow >= deadline)
            {
                throw new TimeoutException("Condition was not met before the timeout.");
            }

            await Task.Delay(TimeSpan.FromMilliseconds(10));
        }
    }
}

[CollectionDefinition(nameof(WakeListenerLoopStitcherCleanupTestCollection))]
public sealed class WakeListenerLoopStitcherCleanupTestCollection;
