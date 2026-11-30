using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.LexicalWakeListenerTestContext;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.LexicalWakeListenerTestCoordinator;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.LexicalWakeListenerTestOutcomes;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.LexicalWakeListenerTestParameters;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(LexicalWakeListenerCoordinatorTests))]
public sealed class LexicalWakeListenerCoordinatorTests
{
    [Fact]
    public async Task RunAsync_WhenLexicalActivation_DispatchesWakeWordDetected()
    {
        var speechClient = new QueuedSpeechInputClient();
        await speechClient.Queue.EnqueueRecordingAsync(CreatePcmAudio(1, 2));
        speechClient.Queue.EnqueueTranscript("Okay");

        var inventory = new WakeWordInventory(["Okay"], []);
        var (context, _) = CreateContext(speechClient);
        var dispatchedEvents = new List<SpeechAssistantEvent>();
        var outcomeSink = CreateRecordingOutcomeSink(dispatchedEvents);

        var loop = CreateLoop();
        var parameters = BuildParameters(inventory);

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        await loop.RunAsync(CreateWakeRuntimeContext(context), outcomeSink, parameters, cts.Token);

        var detected = Assert.IsType<SpeechAssistantWakeWordDetectedEvent>(Assert.Single(dispatchedEvents));
        Assert.Equal("Okay", detected.Transcript);
        Assert.Equal(CorrelationId, detected.CorrelationId);
    }

    // Der modellierte Aktivierungston bestätigt den Treffer vor der nächsten Sprachausgabe.
    [Fact]
    public async Task RunAsync_WhenLexicalActivation_PlaysTheModeledActivationEarcon()
    {
        var speechClient = new QueuedSpeechInputClient();
        await speechClient.Queue.EnqueueRecordingAsync(CreatePcmAudio(1, 2));
        speechClient.Queue.EnqueueTranscript("Okay");

        var earcon = new RecordingEarconPlayer();
        var inventory = new WakeWordInventory(["Okay"], []) { ActivatedEarconId = EarconId.FlowAck };
        var (context, _) = CreateContext(speechClient, earconPlayer: earcon);
        var outcomeSink = CreateRecordingOutcomeSink([]);

        var loop = CreateLoop();

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        await loop.RunAsync(CreateWakeRuntimeContext(context), outcomeSink, BuildParameters(inventory), cts.Token);

        Assert.Contains(EarconId.FlowAck, earcon.PlayedEarcons);
    }

    // Ohne modellierten Aktivierungston darf der Ablauf keinen Ersatzton erfinden.
    [Fact]
    public async Task RunAsync_WhenNoActivationEarconIsModeled_PlaysNothingOnActivation()
    {
        var speechClient = new QueuedSpeechInputClient();
        await speechClient.Queue.EnqueueRecordingAsync(CreatePcmAudio(1, 2));
        speechClient.Queue.EnqueueTranscript("Okay");

        var earcon = new RecordingEarconPlayer();
        var inventory = new WakeWordInventory(["Okay"], []);
        var (context, _) = CreateContext(speechClient, earconPlayer: earcon);
        var outcomeSink = CreateRecordingOutcomeSink([]);

        var loop = CreateLoop();

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        await loop.RunAsync(CreateWakeRuntimeContext(context), outcomeSink, BuildParameters(inventory), cts.Token);

        Assert.Empty(earcon.PlayedEarcons);
    }

    [Fact]
    public async Task RunAsync_WhenArbitratorReturnsStitch_DispatchesActivationFromStitchedEvaluation()
    {
        var speechClient = new QueuedSpeechInputClient();
        await speechClient.Queue.EnqueueRecordingAsync(CreatePcmAudio(9));
        speechClient.Queue.EnqueueTranscript("hilfe");

        var inventory = new WakeWordInventory(["Okay"], []);
        var (context, _) = CreateContext(speechClient);
        var dispatchedEvents = new List<SpeechAssistantEvent>();
        var outcomeSink = CreateRecordingOutcomeSink(dispatchedEvents);

        var stitchedEvaluation = new WakeWordActivationEvaluation(
            WakeWordActivationStatus.LeadingWakeWordDetected,
            "Okay hilfe",
            "hilfe",
            ConfidencePercent: 80);

        var fakeArbitrator = new FakeWakeArbitrator(_ => new WakeArbitrationOutcomeStitch(
            "Okay hilfe",
            "hilfe",
            stitchedEvaluation));

        var loop = CreateLoop(fakeArbitrator);
        var parameters = BuildParameters(inventory);

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        await loop.RunAsync(CreateWakeRuntimeContext(context), outcomeSink, parameters, cts.Token);

        var detected = Assert.IsType<SpeechAssistantWakeWordDetectedEvent>(Assert.Single(dispatchedEvents));
        Assert.Equal("Okay hilfe", detected.Transcript);
        Assert.Equal("hilfe", detected.CommandText);
        Assert.Equal(80, detected.ConfidencePercent);
        Assert.True(detected.HasCommandText);
    }

    [Fact]
    public async Task RunAsync_WhenArbitratorReturnsMiss_DispatchesWakeWordMissedAndContinues()
    {
        var speechClient = new QueuedSpeechInputClient();
        await speechClient.Queue.EnqueueRecordingAsync(CreatePcmAudio(7));
        speechClient.Queue.EnqueueTranscript("noise");

        var inventory = new WakeWordInventory(["Okay"], []);
        var (context, _) = CreateContext(speechClient);
        var dispatchedEvents = new List<SpeechAssistantEvent>();
        var outcomeSink = CreateRecordingOutcomeSink(dispatchedEvents);

        var missEvaluation = new WakeWordActivationEvaluation(
            WakeWordActivationStatus.MissingLeadingWakeWord,
            "noise",
            string.Empty,
            ConfidencePercent: 30);

        var fakeArbitrator = new FakeWakeArbitrator(_ =>
            new WakeArbitrationOutcomeMiss(missEvaluation, stitchStartedTranscriptText: null));

        var loop = CreateLoop(fakeArbitrator);
        var parameters = BuildParameters(inventory);

        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(300));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            loop.RunAsync(CreateWakeRuntimeContext(context), outcomeSink, parameters, cts.Token).AsTask());

        var miss = Assert.Single(dispatchedEvents.OfType<SpeechAssistantWakeWordMissedEvent>());
        Assert.Equal(nameof(WakeWordActivationStatus.MissingLeadingWakeWord), miss.Status);
        Assert.Equal(30, miss.ConfidencePercent);
    }
}

[CollectionDefinition(nameof(LexicalWakeListenerCoordinatorTests))]
public sealed class LexicalWakeListenerTestCollection
{
}
