using Moq;
using Sprechen.Mda.Contracts.V1.VoiceInterfaces;
using AppSpeechTranscript = Sprechen.Speech.App.Contracts.Services.SpeechTranscript;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(ListenForWakeWordEffectTests))]
public sealed class ListenForWakeWordEffectCancellationTests
{
    [Fact]
    public async Task ExecuteAsync_WhenTranscriptDoesNotContainWakeWord_DoesNotDispatchBeforeCancellation()
    {
        var utterance = new CapturedSpeechAudio(SpeechAudioMimeType.Pcm, new[] { new byte[] { 1 } });
        var secondRecordStarted = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var recordCalls = 0;

        var speechClient = new Mock<ISpeechInputClient>(MockBehavior.Strict);
        speechClient.As<IModeAwareSpeechCaptureClient>()
            .Setup(client => client.RecordAsync(SpeechCaptureMode.ActivationListening, It.IsAny<CancellationToken>()))
            .Returns(async (SpeechCaptureMode _, CancellationToken cancellationToken) =>
            {
                recordCalls++;

                if (recordCalls == 1)
                {
                    return utterance;
                }

                secondRecordStarted.TrySetResult(true);
                await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
                return utterance;
            });

        speechClient
            .Setup(client => client.SpeechToTextAsync(utterance, "de", It.IsAny<Sprechen.Speech.App.Contracts.Services.RecognitionProfile>(), It.IsAny<CancellationToken>(), It.IsAny<Sprechen.Speech.App.Contracts.Services.SpeechKeyterms?>()))
            .ReturnsAsync(new AppSpeechTranscript("Thema", 38));

        var wakeWordProvider = new FixedWakeWordProvider(new[] { "Okay" }, EarconId.WakeWordNotRecognized);
        var earconPlayer = new RecordingEarconPlayer();
        var run = new WakeListenerEffectTestRun(speechClient.Object, wakeWordProvider, earconPlayer);

        using var cts = new CancellationTokenSource();
        var executeTask = run.StartListening(cts.Token);

        await secondRecordStarted.Task.WaitAsync(TimeSpan.FromSeconds(1));

        cts.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => executeTask);

        Assert.Contains(
            run.Trace.Entries,
            entry => entry.Scope == SpeechAssistantTraceScope.WakeWordEffect
                && entry.Level == SpeechAssistantTraceLevel.Warning
                && entry.Message == "Wake-word transcription did not match the modeled inventory. confidence=38");

        var distinctCorrelationIds = run.Trace.Entries
            .Select(entry => entry.CorrelationId)
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        Assert.Single(distinctCorrelationIds);

        var missEvent = Assert.Single(run.DispatchedEvents.OfType<SpeechAssistantWakeWordMissedEvent>());
        Assert.Equal(38, missEvent.ConfidencePercent);
        Assert.Equal(nameof(WakeWordActivationStatus.MissingLeadingWakeWord), missEvent.Status);
        Assert.Equal(EarconId.WakeWordNotRecognized, Assert.Single(earconPlayer.PlayedEarcons));
    }
}
