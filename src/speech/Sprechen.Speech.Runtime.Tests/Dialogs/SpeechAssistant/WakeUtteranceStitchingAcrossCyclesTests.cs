using Sprechen.Mda.Contracts.V1.VoiceInterfaces;
using Sprechen.Speech.Runtime.Tests.TestDoubles;
using Sprechen.Speech.State;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

/// <summary>
/// Prüft das Zusammensetzen von Okay und Hilfe aus zwei Aufnahmen zur Aktivierungsphrase.
/// Innerhalb des Zeitfensters entsteht eine Aktivierung ohne verbleibenden Befehl.
/// Nach Ablauf des Fensters oder bei einem unpassenden zweiten Transkript folgt die
/// Fehlerquittierung. Der zunächst gespeicherte Präfix allein löst keine Quittierung aus.
/// </summary>
public sealed class WakeUtteranceStitchingAcrossCyclesTests
{
    [Fact]
    public async Task ExecuteAsync_OkayThenHilfeAcrossTwoCycles_InWindow_StitchesIntoSingleDetectedEventAndStaysSilent()
    {
        var fixture = await WakeUtteranceStitchingFixture.CreateAsync("Hilfe", confidencePercent: 94, maxInterCyclePauseMs: 1500);
        var dispatchedEvents = fixture.DispatchedEvents;

        using var cts = new CancellationTokenSource();
        var executeTask = fixture.StartListening(cts.Token);

        var waitDeadline = DateTimeOffset.UtcNow + TimeSpan.FromSeconds(5);
        while (executeTask.Status == TaskStatus.WaitingForActivation
            && !executeTask.IsCompleted
            && DateTimeOffset.UtcNow < waitDeadline)
        {
            SpeechAssistantWakeWordDetectedEvent? detected;
            lock (dispatchedEvents)
            {
                detected = dispatchedEvents.OfType<SpeechAssistantWakeWordDetectedEvent>().FirstOrDefault();
            }

            if (detected is not null)
            {
                break;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(10));
        }

        await CancelListeningAsync(cts, executeTask);

        var detectedEvents = dispatchedEvents.OfType<SpeechAssistantWakeWordDetectedEvent>().ToArray();
        Assert.Single(detectedEvents);
        Assert.Equal("Okay Hilfe", detectedEvents[0].Transcript);
        Assert.Equal(string.Empty, detectedEvents[0].CommandText);

        Assert.Empty(dispatchedEvents.OfType<SpeechAssistantWakeWordMissedEvent>());
        Assert.Empty(fixture.EarconPlayer.PlayedEarcons);
    }

    [Fact]
    public async Task ExecuteAsync_OkayThenHilfeAcrossTwoCycles_OutOfWindow_FallsThroughToWakeMiss()
    {
        var fixture = await WakeUtteranceStitchingFixture.CreateAsync(
            "Hilfe", confidencePercent: 94, maxInterCyclePauseMs: 1, secondRecordingDelay: TimeSpan.FromMilliseconds(50));

        using var cts = new CancellationTokenSource();
        var executeTask = fixture.StartListening(cts.Token);

        await fixture.WaitForSecondCycleAsync();
        await CancelListeningAsync(cts, executeTask);

        Assert.DoesNotContain(fixture.DispatchedEvents, @event => @event is SpeechAssistantWakeWordDetectedEvent);

        var missEvents = fixture.DispatchedEvents.OfType<SpeechAssistantWakeWordMissedEvent>().ToArray();
        Assert.Single(missEvents);
        Assert.Equal(nameof(WakeWordActivationStatus.MissingLeadingWakeWord), missEvents[0].Status);
        Assert.Contains(
            fixture.Trace.Entries,
            entry => entry.Scope == SpeechAssistantTraceScope.PostWakeWordRecovery
                && entry.Message == "wake stitch expired previousPrefixLen=4");

        Assert.Single(fixture.EarconPlayer.PlayedEarcons);
        Assert.Equal(EarconId.WakeWordNotRecognized, fixture.EarconPlayer.PlayedEarcons[0]);
    }

    [Fact]
    public async Task ExecuteAsync_OkayThenUnrelatedTranscriptAcrossTwoCycles_EmitsNoOpTelemetryAndFallsThroughToWakeMiss()
    {
        var fixture = await WakeUtteranceStitchingFixture.CreateAsync("Thema", confidencePercent: 41, maxInterCyclePauseMs: 1500);

        using var cts = new CancellationTokenSource();
        var executeTask = fixture.StartListening(cts.Token);

        await fixture.WaitForSecondCycleAsync();
        await CancelListeningAsync(cts, executeTask);

        Assert.DoesNotContain(fixture.DispatchedEvents, @event => @event is SpeechAssistantWakeWordDetectedEvent);
        Assert.Single(fixture.DispatchedEvents.OfType<SpeechAssistantWakeWordMissedEvent>());
        Assert.Contains(
            fixture.Trace.Entries,
            entry => entry.Scope == SpeechAssistantTraceScope.PostWakeWordRecovery
                && entry.Message == "wake stitch noop transcriptLen=5");
        Assert.Single(fixture.EarconPlayer.PlayedEarcons);
        Assert.Equal(EarconId.WakeWordNotRecognized, fixture.EarconPlayer.PlayedEarcons[0]);
    }

    private static async Task CancelListeningAsync(CancellationTokenSource cts, Task executeTask)
    {
        cts.Cancel();
        try
        {
            await executeTask;
        }
        catch (OperationCanceledException)
        {
        }
    }
}

file sealed class WakeUtteranceStitchingFixture
{
    private readonly SpeechAssistantContext _context;
    private readonly IEventDispatcher<SpeechAssistantEvent> _dispatcher;

    private WakeUtteranceStitchingFixture(ScriptedSpeechInputClient speechClient, IWakeWordProvider wakeWordProvider)
    {
        SpeechClient = speechClient;
        Trace = new RecordingSpeechAssistantTrace();
        EarconPlayer = new RecordingEarconPlayer();
        _context = WakeListenerLoopTestFixture.CreateContext(SpeechClient, wakeWordProvider, Trace, EarconPlayer);

        DispatchedEvents = new List<SpeechAssistantEvent>();
        _dispatcher = WakeListenerLoopTestFixture.CreateRecordingDispatcher(DispatchedEvents).Object;
    }

    private ScriptedSpeechInputClient SpeechClient { get; }
    public RecordingSpeechAssistantTrace Trace { get; }
    public RecordingEarconPlayer EarconPlayer { get; }
    public List<SpeechAssistantEvent> DispatchedEvents { get; }

    public static async Task<WakeUtteranceStitchingFixture> CreateAsync(
        string secondTranscript,
        int confidencePercent,
        int maxInterCyclePauseMs,
        TimeSpan? secondRecordingDelay = null)
    {
        var speechClient = new ScriptedSpeechInputClient();
        var utterance1 = WakeListenerLoopTestFixture.CreateUtterance(1);
        var utterance2 = WakeListenerLoopTestFixture.CreateUtterance(2);
        await speechClient.Script.EnqueueRecordStepAsync(_ => Task.FromResult(utterance1));
        await speechClient.Script.EnqueueRecordStepAsync(secondRecordingDelay is { } delay
            ? async ct =>
            {
                await Task.Delay(delay, ct);
                return utterance2;
            }
            : _ => Task.FromResult(utterance2));
        speechClient.Script.EnqueueTranscript("Okay", confidencePercent: 80);
        speechClient.Script.EnqueueTranscript(secondTranscript, confidencePercent);

        var window = new WakeUtteranceWindow
        {
            MaxInterCyclePauseMs = maxInterCyclePauseMs,
            MaxCarriedCycles = 1,
            PrefixOnlyFirstCycleAccepted = true
        };
        var wakeWordProvider = new FixedWakeWordProvider(["okay hilfe"], EarconId.WakeWordNotRecognized, window);
        return new WakeUtteranceStitchingFixture(speechClient, wakeWordProvider);
    }

    public Task StartListening(CancellationToken cancellationToken)
    {
        var effect = new ListenForWakeWordEffect("de");
        return effect.ExecuteAsync(_context, _dispatcher, cancellationToken).AsTask();
    }

    public async Task WaitForSecondCycleAsync()
    {
        var waitDeadline = DateTimeOffset.UtcNow + TimeSpan.FromSeconds(5);
        while (SpeechClient.SpeechToTextCallCount < 2 && DateTimeOffset.UtcNow < waitDeadline)
        {
            await Task.Delay(TimeSpan.FromMilliseconds(10));
        }

        // Vor dem Abbruch bleibt kurz Zeit, den zweiten Erkennungsfehlschlag zu verarbeiten.
        await Task.Delay(TimeSpan.FromMilliseconds(50));
    }
}
