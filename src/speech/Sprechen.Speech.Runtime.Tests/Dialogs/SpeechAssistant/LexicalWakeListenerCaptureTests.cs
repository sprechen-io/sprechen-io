using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.LexicalWakeListenerTestContext;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.LexicalWakeListenerTestCoordinator;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.LexicalWakeListenerTestOutcomes;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.LexicalWakeListenerTestParameters;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(LexicalWakeListenerCoordinatorTests))]
public sealed class LexicalWakeListenerCaptureTests
{
    [Fact]
    public async Task RunAsync_WhenContinuousSegmentStreamSourceIsAvailable_UsesItInsteadOfCompatibilityCapture()
    {
        var speechClient = new QueuedSpeechInputClient();
        speechClient.Queue.EnqueueTranscript("Okay Hilfe");
        var wakeSegmentSource = new QueuedContinuousSegmentStreamSource();
        await wakeSegmentSource.EnqueueSegmentAsync(CreatePcmAudio(1, 2, 3));

        var inventory = new WakeWordInventory(["Okay"], []);
        var context = CreateContinuousCaptureContext(speechClient, wakeSegmentSource);
        var dispatchedEvents = new List<SpeechAssistantEvent>();
        var outcomeSink = CreateRecordingOutcomeSink(dispatchedEvents);

        var loop = CreateLoop();

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        await loop.RunAsync(CreateWakeRuntimeContext(context), outcomeSink, BuildParameters(inventory), cts.Token);

        var detected = Assert.IsType<SpeechAssistantWakeWordDetectedEvent>(Assert.Single(dispatchedEvents));
        Assert.Equal("Okay Hilfe", detected.Transcript);
        Assert.Equal("hilfe", detected.CommandText);
        Assert.Equal(1, wakeSegmentSource.BeginListeningCallCount);
        Assert.Equal(1, wakeSegmentSource.CaptureNextSegmentCallCount);
        Assert.Equal(1, wakeSegmentSource.StopListeningCallCount);
        Assert.Equal(0, speechClient.RecordCallCount);
    }

    [Fact]
    public async Task RunAsync_WhenCaptureFailsRepeatedly_PacesRetriesWithExponentialBackoffInsteadOfHotLooping()
    {
        // Sofortige Aufnahmefehler brauchen wachsende Pausen statt einer ungebremsten Schleife.
        // Der Testzugang protokolliert vier Wartezeiten und bricht ab, ohne sie tatsächlich abzuwarten.
        var speechClient = new QueuedSpeechInputClient();
        var wakeSegmentSource = new QueuedContinuousSegmentStreamSource
        {
            CaptureNextSegmentFailure = new InvalidOperationException("capture broke"),
        };

        var inventory = new WakeWordInventory(["Okay"], []);
        var context = CreateContinuousCaptureContext(speechClient, wakeSegmentSource);

        var dispatchedEvents = new List<SpeechAssistantEvent>();
        var outcomeSink = CreateRecordingOutcomeSink(dispatchedEvents);

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var pacer = new RecordingWakeCaptureRetryPacer(cancelAfterFailures: 4, cts);
        var loop = CreateLoop(captureFailureBackoff: new ExponentialBackoffPolicy(), captureRetryPacer: pacer);

        await loop.RunAsync(CreateWakeRuntimeContext(context), outcomeSink, BuildParameters(inventory), cts.Token);

        Assert.Equal(
            new[]
            {
                TimeSpan.FromMilliseconds(200),
                TimeSpan.FromMilliseconds(400),
                TimeSpan.FromMilliseconds(800),
                TimeSpan.FromMilliseconds(1600),
            },
            pacer.RequestedDelays);
        Assert.Equal(4, wakeSegmentSource.CaptureNextSegmentCallCount);
        Assert.Empty(dispatchedEvents);
    }
}
