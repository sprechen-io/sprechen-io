using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.LexicalWakeListenerTestContext;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.LexicalWakeListenerTestCoordinator;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.LexicalWakeListenerTestOutcomes;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.LexicalWakeListenerTestParameters;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(LexicalWakeListenerCoordinatorTests))]
public sealed class LexicalWakeListenerTranscriptionTests
{
    [Fact]
    public async Task RunAsync_WhenTranscriptionReturnsEmpty_RetriesUntilWakeWordDetected()
    {
        var speechClient = new QueuedSpeechInputClient();
        await speechClient.Queue.EnqueueRecordingAsync(CreatePcmAudio(1));
        await speechClient.Queue.EnqueueRecordingAsync(CreatePcmAudio(2));
        speechClient.Queue.EnqueueTranscript(string.Empty);
        speechClient.Queue.EnqueueTranscript("Okay");

        var inventory = new WakeWordInventory(["Okay"], []);
        var (context, _) = CreateContext(speechClient);
        var dispatchedEvents = new List<SpeechAssistantEvent>();
        var outcomeSink = CreateRecordingOutcomeSink(dispatchedEvents);

        var loop = CreateLoop();

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        await loop.RunAsync(CreateWakeRuntimeContext(context), outcomeSink, BuildParameters(inventory), cts.Token);

        var detected = Assert.IsType<SpeechAssistantWakeWordDetectedEvent>(Assert.Single(dispatchedEvents));
        Assert.Equal("Okay", detected.Transcript);
        Assert.Equal(2, speechClient.RecordCallCount);
        Assert.Equal(2, speechClient.SpeechToTextCallCount);
    }

    [Fact]
    public async Task RunAsync_WhenTranscriptionIsCancelledByTheFarSide_KeepsListening()
    {
        var speechClient = new QueuedSpeechInputClient();
        await speechClient.Queue.EnqueueRecordingAsync(CreatePcmAudio(1));
        await speechClient.Queue.EnqueueRecordingAsync(CreatePcmAudio(2));

        // Ein Erkennungsabbruch ohne Abbruch des Aufrufers darf die aktive Zuhörsitzung
        // nicht beenden; nachfolgende Aufnahmen müssen weiter verarbeitet werden.
        speechClient.Queue.EnqueueSpeechToTextException(new OperationCanceledException("backend cancelled"));
        speechClient.Queue.EnqueueTranscript("Okay");

        var inventory = new WakeWordInventory(["Okay"], []);
        var (context, _) = CreateContext(speechClient);
        var dispatchedEvents = new List<SpeechAssistantEvent>();
        var outcomeSink = CreateRecordingOutcomeSink(dispatchedEvents);

        var loop = CreateLoop();

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        await loop.RunAsync(CreateWakeRuntimeContext(context), outcomeSink, BuildParameters(inventory), cts.Token);

        var detected = Assert.IsType<SpeechAssistantWakeWordDetectedEvent>(Assert.Single(dispatchedEvents));
        Assert.Equal("Okay", detected.Transcript);
        Assert.Equal(2, speechClient.RecordCallCount);
    }

    [Fact]
    public async Task RunAsync_TellsTheRecognizerWhatTheWakeTurnIsListeningFor()
    {
        // Die Erkennung benötigt die konfigurierten Aktivierungsformen als Hinweise,
        // einschließlich des entscheidenden Namensteils und nicht nur vollständiger Phrasen.
        var speechClient = new QueuedSpeechInputClient();
        await speechClient.Queue.EnqueueRecordingAsync(CreatePcmAudio(1, 2));
        speechClient.Queue.EnqueueTranscript("Okay Alex");

        var inventory = new WakeWordInventory(["Okay Alex", "Hey Alex"], ["Ok Alex"]);
        var (context, _) = CreateContext(speechClient);
        var outcomeSink = CreateRecordingOutcomeSink([]);
        var loop = CreateLoop();

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        await loop.RunAsync(CreateWakeRuntimeContext(context), outcomeSink, BuildParameters(inventory), cts.Token);

        var keyterms = Assert.Single(speechClient.ObservedKeyterms);
        Assert.NotNull(keyterms);
        Assert.Contains("Okay Alex", keyterms.Terms, StringComparer.OrdinalIgnoreCase);
        Assert.Contains("Hey Alex", keyterms.Terms, StringComparer.OrdinalIgnoreCase);
        Assert.Contains("Ok Alex", keyterms.Terms, StringComparer.OrdinalIgnoreCase);
        Assert.Contains("Alex", keyterms.Terms, StringComparer.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task RunAsync_WhenTranscriptionKeepsFaulting_PacesTheRetriesInsteadOfSpinning()
    {
        // Wiederholte Erkennungsfehler verlangen wachsende Pausen, auch wenn jede Aufnahme
        // erfolgreich war. Der Aufnahmeerfolg darf die eigene Erkennungsfehlerfolge nicht zurücksetzen.
        var speechClient = new QueuedSpeechInputClient();
        for (var i = 0; i < 3; i++)
        {
            await speechClient.Queue.EnqueueRecordingAsync(CreatePcmAudio(1));
        }

        speechClient.Queue.EnqueueSpeechToTextException(new OperationCanceledException("backend cancelled"));
        speechClient.Queue.EnqueueSpeechToTextException(new OperationCanceledException("backend cancelled"));
        speechClient.Queue.EnqueueTranscript("Okay");

        var inventory = new WakeWordInventory(["Okay"], []);
        var (context, _) = CreateContext(speechClient);
        var dispatchedEvents = new List<SpeechAssistantEvent>();
        var outcomeSink = CreateRecordingOutcomeSink(dispatchedEvents);
        using var pacerCancellation = new CancellationTokenSource();
        var pacer = new RecordingWakeCaptureRetryPacer(cancelAfterFailures: int.MaxValue, pacerCancellation);
        var loop = CreateLoop(captureRetryPacer: pacer);

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        await loop.RunAsync(CreateWakeRuntimeContext(context), outcomeSink, BuildParameters(inventory), cts.Token);

        var detected = Assert.IsType<SpeechAssistantWakeWordDetectedEvent>(Assert.Single(dispatchedEvents));
        Assert.Equal("Okay", detected.Transcript);

        Assert.Equal(
            new[] { TimeSpan.FromMilliseconds(200), TimeSpan.FromMilliseconds(400) },
            pacer.RequestedDelays);
    }

    [Fact]
    public async Task RunAsync_WhenTranscriptionFaultsAreInterleavedWithHealthyCaptures_KeepsEscalatingItsOwnStreak()
    {
        // Erfolgreiche Aufnahmen zwischen vier Erkennungsfehlern dürfen deren steigende Wartezeit nicht wieder auf den Anfangswert setzen.
        var speechClient = new QueuedSpeechInputClient();
        for (var i = 0; i < 5; i++)
        {
            await speechClient.Queue.EnqueueRecordingAsync(CreatePcmAudio(1));
        }

        for (var i = 0; i < 4; i++)
        {
            speechClient.Queue.EnqueueSpeechToTextException(new OperationCanceledException("backend cancelled"));
        }

        speechClient.Queue.EnqueueTranscript("Okay");

        var inventory = new WakeWordInventory(["Okay"], []);
        var (context, _) = CreateContext(speechClient);
        var dispatchedEvents = new List<SpeechAssistantEvent>();
        var outcomeSink = CreateRecordingOutcomeSink(dispatchedEvents);
        using var pacerCancellation = new CancellationTokenSource();
        var pacer = new RecordingWakeCaptureRetryPacer(cancelAfterFailures: int.MaxValue, pacerCancellation);
        var loop = CreateLoop(captureFailureBackoff: new ExponentialBackoffPolicy(), captureRetryPacer: pacer);

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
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
        var detected = Assert.IsType<SpeechAssistantWakeWordDetectedEvent>(Assert.Single(dispatchedEvents));
        Assert.Equal("Okay", detected.Transcript);
    }

    [Fact]
    public async Task RunAsync_WhenTranscriptionRecoversBetweenFaults_RestartsTheTranscriptionBackoff()
    {
        // Erst ein erfolgreiches Transkript setzt die Erkennungsfehlerfolge zurück;
        // der nächste unabhängige Fehler beginnt dann wieder mit der ersten Wartezeit.
        var speechClient = new QueuedSpeechInputClient();
        for (var i = 0; i < 5; i++)
        {
            await speechClient.Queue.EnqueueRecordingAsync(CreatePcmAudio(1));
        }

        speechClient.Queue.EnqueueSpeechToTextException(new OperationCanceledException("backend cancelled"));
        speechClient.Queue.EnqueueSpeechToTextException(new OperationCanceledException("backend cancelled"));
        speechClient.Queue.EnqueueTranscript("nichts dergleichen");
        speechClient.Queue.EnqueueSpeechToTextException(new OperationCanceledException("backend cancelled"));
        speechClient.Queue.EnqueueTranscript("Okay");

        var inventory = new WakeWordInventory(["Okay"], []);
        var (context, _) = CreateContext(speechClient);
        var dispatchedEvents = new List<SpeechAssistantEvent>();
        var outcomeSink = CreateRecordingOutcomeSink(dispatchedEvents);
        using var pacerCancellation = new CancellationTokenSource();
        var pacer = new RecordingWakeCaptureRetryPacer(cancelAfterFailures: int.MaxValue, pacerCancellation);
        var loop = CreateLoop(captureFailureBackoff: new ExponentialBackoffPolicy(), captureRetryPacer: pacer);

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        await loop.RunAsync(CreateWakeRuntimeContext(context), outcomeSink, BuildParameters(inventory), cts.Token);

        Assert.Equal(
            new[]
            {
                TimeSpan.FromMilliseconds(200),
                TimeSpan.FromMilliseconds(400),
                TimeSpan.FromMilliseconds(200),
            },
            pacer.RequestedDelays);
    }
}
