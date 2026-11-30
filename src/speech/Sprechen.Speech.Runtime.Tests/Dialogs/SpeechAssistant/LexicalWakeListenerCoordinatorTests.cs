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
        var speechClient = await WakeWordEffectScenario.QueueWakeWordAsync();

        var (context, _) = CreateContext(speechClient);
        var (outcomeSink, dispatchedEvents) = CreateRecordingOutcomeSink();

        await RunLexicalAsync(CreateLoop(), context, outcomeSink, BuildOkayParameters());

        var detected = Assert.IsType<SpeechAssistantWakeWordDetectedEvent>(Assert.Single(dispatchedEvents));
        Assert.Equal("Okay", detected.Transcript);
        Assert.Equal(CorrelationId, detected.CorrelationId);
    }

    // Der modellierte Aktivierungston bestätigt den Treffer vor der nächsten Sprachausgabe.
    [Fact]
    public async Task RunAsync_WhenLexicalActivation_PlaysTheModeledActivationEarcon()
    {
        var earcon = await RunLexicalActivationAsync(EarconId.FlowAck);

        Assert.Contains(EarconId.FlowAck, earcon.PlayedEarcons);
    }

    // Ohne modellierten Aktivierungston darf der Ablauf keinen Ersatzton erfinden.
    [Fact]
    public async Task RunAsync_WhenNoActivationEarconIsModeled_PlaysNothingOnActivation()
    {
        var earcon = await RunLexicalActivationAsync(null);

        Assert.Empty(earcon.PlayedEarcons);
    }

    [Fact]
    public async Task RunAsync_WhenArbitratorReturnsStitch_DispatchesActivationFromStitchedEvaluation()
    {
        var speechClient = new QueuedSpeechInputClient();
        await speechClient.Queue.EnqueueRecordingAsync(CreatePcmAudio(9));
        speechClient.Queue.EnqueueTranscript("hilfe");

        var (context, _) = CreateContext(speechClient);
        var (outcomeSink, dispatchedEvents) = CreateRecordingOutcomeSink();

        var stitchedEvaluation = new WakeWordActivationEvaluation(
            WakeWordActivationStatus.LeadingWakeWordDetected,
            "Okay hilfe",
            "hilfe",
            ConfidencePercent: 80);

        var fakeArbitrator = new FakeWakeArbitrator(_ => new WakeArbitrationOutcomeStitch(
            "Okay hilfe",
            "hilfe",
            stitchedEvaluation));

        await RunLexicalAsync(CreateLoop(fakeArbitrator), context, outcomeSink, BuildOkayParameters());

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

        var (context, _) = CreateContext(speechClient);
        var (outcomeSink, dispatchedEvents) = CreateRecordingOutcomeSink();

        var missEvaluation = new WakeWordActivationEvaluation(
            WakeWordActivationStatus.MissingLeadingWakeWord,
            "noise",
            string.Empty,
            ConfidencePercent: 30);

        var fakeArbitrator = new FakeWakeArbitrator(_ =>
            new WakeArbitrationOutcomeMiss(missEvaluation, stitchStartedTranscriptText: null));

        var loop = CreateLoop(fakeArbitrator);
        var parameters = BuildOkayParameters();

        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(300));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            loop.RunAsync(CreateWakeRuntimeContext(context), outcomeSink, parameters, cts.Token).AsTask());

        var miss = Assert.Single(dispatchedEvents.OfType<SpeechAssistantWakeWordMissedEvent>());
        Assert.Equal(nameof(WakeWordActivationStatus.MissingLeadingWakeWord), miss.Status);
        Assert.Equal(30, miss.ConfidencePercent);
    }

    private static async Task<RecordingEarconPlayer> RunLexicalActivationAsync(EarconId? activatedEarconId)
    {
        var speechClient = await WakeWordEffectScenario.QueueWakeWordAsync();
        var earcon = new RecordingEarconPlayer();
        var (context, _) = CreateContext(speechClient, earconPlayer: earcon);
        var outcomeSink = CreateRecordingOutcomeSink([]);

        await RunLexicalAsync(CreateLoop(), context, outcomeSink, BuildOkayParameters(activatedEarconId));

        return earcon;
    }
}

[CollectionDefinition(nameof(LexicalWakeListenerCoordinatorTests))]
public sealed class LexicalWakeListenerTestCollection
{
}
