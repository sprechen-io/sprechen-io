namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(LexicalWakeListenerCoordinatorTests))]
public sealed class LexicalWakeListenerMicrophoneOutageTests
{
    [Fact]
    public async Task RunAsync_WhenPermissionIsDenied_ReacquiresNoFasterThanTheAnnouncementCadence()
    {
        // Bei Fehlerschwelle 2 bleibt der erste Wiederholungsversuch schnell; nach der
        // Ausfallansage müssen weitere Versuche die modellierte Pause von 30 Sekunden anfordern.
        var speechClient = new QueuedSpeechInputClient();
        var wakeSegmentSource = new QueuedContinuousSegmentStreamSource
        {
            CaptureNextSegmentFailure = new MicrophoneAcquisitionException(MicrophoneAcquisitionFailureCode.PermissionDenied),
        };

        var run = new LexicalWakeMicrophoneTestRun(speechClient, wakeSegmentSource, unavailableThreshold: 2);
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var pacer = new RecordingWakeCaptureRetryPacer(cancelAfterFailures: 3, cts);
        var recordingTts = new RecordingTextToSpeechPlayer();

        await run.RunAsync(recordingTts, pacer, cts.Token);

        var call = Assert.Single(recordingTts.Calls);
        Assert.Equal("Zugriff blockiert.", call.Text);
        Assert.Equal(3, pacer.RequestedDelays.Count);
        Assert.True(pacer.RequestedDelays[0] < TimeSpan.FromSeconds(1), $"first retry must stay fast, was {pacer.RequestedDelays[0]}");
        Assert.Equal(TimeSpan.FromSeconds(30), pacer.RequestedDelays[1]);
        Assert.Equal(TimeSpan.FromSeconds(30), pacer.RequestedDelays[2]);
    }

    [Fact]
    public async Task RunAsync_WhenListeningStartupFails_AnnouncesTheOutageAndRetriesWithoutASecondCapturePath()
    {
        // Ein bereits beim Start fehlendes Mikrofon verlangt dieselbe Ausfallansage und
        // Wiederholung wie ein späterer Verlust. Der Einzelaufnahmeweg darf nicht einspringen.
        var speechClient = new ScriptedSpeechInputClient();
        var wakeSegmentSource = new QueuedContinuousSegmentStreamSource
        {
            BeginListeningFailure = new ContinuousSegmentStreamUnavailableException(
                "not available",
                new MicrophoneAcquisitionException(MicrophoneAcquisitionFailureCode.DeviceNotFound)),
        };

        var run = new LexicalWakeMicrophoneTestRun(speechClient, wakeSegmentSource, unavailableThreshold: 1);
        var recordingTts = new RecordingTextToSpeechPlayer();
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var pacer = new RecordingWakeCaptureRetryPacer(cancelAfterFailures: 2, cts);

        await run.RunAsync(recordingTts, pacer, cts.Token);

        var call = Assert.Single(recordingTts.Calls);
        Assert.Equal("Kein Mikrofon gefunden.", call.Text);
        Assert.Equal(2, pacer.RequestedDelays.Count);
        Assert.Empty(run.DispatchedEvents);
        Assert.Empty(speechClient.RecordModes);
        Assert.Equal(2, wakeSegmentSource.BeginListeningCallCount);
        Assert.Equal(0, wakeSegmentSource.CaptureNextSegmentCallCount);
        Assert.Equal(1, wakeSegmentSource.StopListeningCallCount);
    }

    [Theory]
    [InlineData(MicrophoneAcquisitionFailureCode.DeviceNotFound, "Kein Mikrofon gefunden.")]
    [InlineData(MicrophoneAcquisitionFailureCode.PermissionDenied, "Zugriff blockiert.")]
    [InlineData(MicrophoneAcquisitionFailureCode.Unavailable, "Mikrofon technisch nicht verfuegbar.")]
    public async Task RunAsync_WhenCaptureIsUnavailable_SpeaksTheReasonSpecificAnnouncementOnce(
        MicrophoneAcquisitionFailureCode failureCode,
        string expectedSpokenText)
    {
        // Die Fixture gibt den Mikrofonfehlercode direkt vor, ohne Browseraufruf.
        // Bei Schwelle 1 folgt die passende Ansage; die unveränderte Uhr verhindert ihre sofortige Wiederholung.
        var speechClient = new QueuedSpeechInputClient();
        var wakeSegmentSource = new QueuedContinuousSegmentStreamSource
        {
            CaptureNextSegmentFailure = new MicrophoneAcquisitionException(failureCode),
        };

        var run = new LexicalWakeMicrophoneTestRun(speechClient, wakeSegmentSource, unavailableThreshold: 1);
        var recordingTts = new RecordingTextToSpeechPlayer();
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var pacer = new RecordingWakeCaptureRetryPacer(cancelAfterFailures: 2, cts);

        await run.RunAsync(recordingTts, pacer, cts.Token);

        var call = Assert.Single(recordingTts.Calls);
        Assert.Equal(expectedSpokenText, call.Text);
        Assert.Equal("de", call.LanguageCode);
    }

    [Fact]
    public async Task RunAsync_WhenUnknownCaptureFailureRepeats_SpeaksGenericMicrophoneAnnouncement()
    {
        // Wiederholte nicht klassifizierte Aufnahmefehler dürfen nicht dauerhaft ohne Ausfallrückmeldung bleiben.
        var speechClient = new QueuedSpeechInputClient();
        var wakeSegmentSource = new QueuedContinuousSegmentStreamSource
        {
            CaptureNextSegmentFailure = new InvalidOperationException("transient glitch, no code"),
        };

        var run = new LexicalWakeMicrophoneTestRun(speechClient, wakeSegmentSource, unavailableThreshold: 1);
        var recordingTts = new RecordingTextToSpeechPlayer();
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var pacer = new RecordingWakeCaptureRetryPacer(cancelAfterFailures: 3, cts);

        await run.RunAsync(recordingTts, pacer, cts.Token);

        var announcement = Assert.Single(recordingTts.Calls);
        Assert.Equal("Mikrofon technisch nicht verfuegbar.", announcement.Text);
    }
}
