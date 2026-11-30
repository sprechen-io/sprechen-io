using Moq;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.LexicalWakeListenerTestContext;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.LexicalWakeListenerTestCoordinator;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.LexicalWakeListenerTestOutcomes;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.LexicalWakeListenerTestParameters;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(LexicalWakeListenerCoordinatorTests))]
public sealed class LexicalWakeListenerMicrophoneRecoveryTests
{
    [Fact]
    public async Task RunAsync_WhenTheDeviceReturnsAfterAFailedListeningStartup_SpeaksRecoveryAndWakes()
    {
        // Nach wieder verfügbarem Gerät muss die erste erfolgreiche Aufnahme die
        // Wiederherstellung melden, bevor die erkannte Aktivierung weitergegeben wird.
        var speechClient = new QueuedSpeechInputClient();
        speechClient.Queue.EnqueueTranscript("Okay");
        var wakeSegmentSource = new QueuedContinuousSegmentStreamSource
        {
            BeginListeningFailure = new ContinuousSegmentStreamUnavailableException(
                "not available",
                new MicrophoneAcquisitionException(MicrophoneAcquisitionFailureCode.Unavailable)),
        };
        await wakeSegmentSource.EnqueueSegmentAsync(CreatePcmAudio(1, 2, 3));

        var context = CreateContinuousCaptureContext(speechClient, wakeSegmentSource);
        var dispatchedEvents = new List<SpeechAssistantEvent>();
        var recordingTts = new RecordingTextToSpeechPlayer();
        var guidance = CreateMicrophoneGuidance(unavailableThreshold: 1);
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var pacer = new RecordingWakeCaptureRetryPacer(
            cancelAfterFailures: int.MaxValue,
            cts,
            afterDelay: _ => wakeSegmentSource.BeginListeningFailure = null);
        var loop = CreateLoop(captureRetryPacer: pacer, microphoneAvailabilityGate: CreateMicGate());

        await loop.RunAsync(
            CreateWakeRuntimeContext(context, guidance, recordingTts),
            CreateRecordingOutcomeSink(dispatchedEvents),
            BuildParameters(new WakeWordInventory(["Okay"], [])),
            cts.Token);

        Assert.Equal(
            ["Mikrofon technisch nicht verfuegbar.", "Mikrofon wieder verfuegbar."],
            recordingTts.Calls.Select(call => call.Text));
        Assert.Single(pacer.RequestedDelays);
        Assert.Equal(2, wakeSegmentSource.BeginListeningCallCount);
        Assert.Equal(1, wakeSegmentSource.CaptureNextSegmentCallCount);
        Assert.IsType<SpeechAssistantWakeWordDetectedEvent>(Assert.Single(dispatchedEvents));
    }

    [Theory]
    [InlineData("stall")]
    [InlineData("ended")]
    public async Task RunAsync_WhenEstablishedCaptureIsInterrupted_AnnouncesOutageThenRecoveryAndReacquires(
        string failureKind)
    {
        var speechClient = new QueuedSpeechInputClient();
        speechClient.Queue.EnqueueTranscript("Okay");
        var wakeSegmentSource = new QueuedContinuousSegmentStreamSource
        {
            CaptureNextSegmentFailure = failureKind == "stall"
                ? new SpeechCaptureStreamStalledException()
                : new SpeechCaptureSessionEndedException(),
        };
        await wakeSegmentSource.EnqueueSegmentAsync(CreatePcmAudio(1, 2, 3));

        var context = CreateContinuousCaptureContext(speechClient, wakeSegmentSource);
        var dispatchedEvents = new List<SpeechAssistantEvent>();
        var recordingTts = new RecordingTextToSpeechPlayer();
        var guidance = CreateMicrophoneGuidance(unavailableThreshold: 1);
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var pacer = new RecordingWakeCaptureRetryPacer(
            cancelAfterFailures: int.MaxValue,
            cts,
            afterDelay: _ => wakeSegmentSource.CaptureNextSegmentFailure = null);
        var loop = CreateLoop(captureRetryPacer: pacer, microphoneAvailabilityGate: CreateMicGate());

        await loop.RunAsync(
            CreateWakeRuntimeContext(context, guidance, recordingTts),
            CreateRecordingOutcomeSink(dispatchedEvents),
            BuildParameters(new WakeWordInventory(["Okay"], [])),
            cts.Token);

        Assert.Equal(
            ["Mikrofon technisch nicht verfuegbar.", "Mikrofon wieder verfuegbar."],
            recordingTts.Calls.Select(call => call.Text));
        Assert.Single(pacer.RequestedDelays);
        Assert.Equal(2, wakeSegmentSource.CaptureNextSegmentCallCount);
        Assert.IsType<SpeechAssistantWakeWordDetectedEvent>(Assert.Single(dispatchedEvents));
    }

    [Fact]
    public async Task RunAsync_WhenOutagePlaybackFails_RetriesOutageBeforeAnnouncingRecovery()
    {
        var speechClient = new QueuedSpeechInputClient();
        speechClient.Queue.EnqueueTranscript("Okay");
        var wakeSegmentSource = new QueuedContinuousSegmentStreamSource
        {
            CaptureNextSegmentFailure = new SpeechCaptureStreamStalledException(),
        };
        await wakeSegmentSource.EnqueueSegmentAsync(CreatePcmAudio(1, 2, 3));

        var context = CreateContinuousCaptureContext(speechClient, wakeSegmentSource);
        var guidance = CreateMicrophoneGuidance(unavailableThreshold: 1);
        var spokenAttempts = new List<string>();
        var textToSpeech = new Mock<ITextToSpeechPlayer>(MockBehavior.Strict);
        textToSpeech
            .Setup(player => player.SpeakAsync(
                It.IsAny<string>(),
                "de",
                1.0d,
                SpokenAnnouncementKind.RecoverableFailure,
                It.IsAny<CancellationToken>()))
            .Returns((string text, string _, double _, SpokenAnnouncementKind _, CancellationToken _) =>
            {
                spokenAttempts.Add(text);
                return spokenAttempts.Count == 1
                    ? Task.FromException(new InvalidOperationException("Simulated first playback failure."))
                    : Task.CompletedTask;
            });

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var pacer = new RecordingWakeCaptureRetryPacer(
            cancelAfterFailures: int.MaxValue,
            cts,
            afterDelay: failureCount =>
            {
                if (failureCount == 2)
                {
                    wakeSegmentSource.CaptureNextSegmentFailure = null;
                }
            });
        var dispatchedEvents = new List<SpeechAssistantEvent>();
        var loop = CreateLoop(captureRetryPacer: pacer, microphoneAvailabilityGate: CreateMicGate());

        await loop.RunAsync(
            CreateWakeRuntimeContext(context, guidance, textToSpeech.Object),
            CreateRecordingOutcomeSink(dispatchedEvents),
            BuildParameters(new WakeWordInventory(["Okay"], [])),
            cts.Token);

        Assert.Equal(
            [
                "Mikrofon technisch nicht verfuegbar.",
                "Mikrofon technisch nicht verfuegbar.",
                "Mikrofon wieder verfuegbar.",
            ],
            spokenAttempts);
        Assert.Equal(2, pacer.RequestedDelays.Count);
        Assert.IsType<SpeechAssistantWakeWordDetectedEvent>(Assert.Single(dispatchedEvents));
    }
}
