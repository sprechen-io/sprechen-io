using Moq;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.LexicalWakeListenerTestContext;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.LexicalWakeListenerTestCoordinator;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.LexicalWakeListenerTestOutcomes;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.LexicalWakeListenerTestParameters;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(LexicalWakeListenerCoordinatorTests))]
public sealed class LexicalWakeListenerAcousticTests
{
    [Fact]
    public async Task RunAsync_WhenAcousticDetectorUnavailable_AppliesLexicalFallbackAndContinuesViaLexicalLoop()
    {
        var speechClient = new QueuedSpeechInputClient();
        await speechClient.Queue.EnqueueRecordingAsync(CreatePcmAudio(1));
        speechClient.Queue.EnqueueTranscript("Okay");

        var inventory = new WakeWordInventory(["Okay"], []);

        var parameters = BuildAcousticParameters(inventory);

        var triggerPolicy = new Mock<IAcousticWakeWordTriggerPolicy>(MockBehavior.Strict);
        triggerPolicy
            .Setup(policy => policy.DetectAsync(
                It.IsAny<AcousticWakeWordDetectorConfiguration>(),
                It.IsAny<IAsyncEnumerable<AcousticWakeWordScoreFrame>>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new AcousticWakeWordDetectorUnavailableException("detector down"));

        var scorer = new Mock<IAcousticWakeWordScorer>(MockBehavior.Strict);
        scorer
            .Setup(s => s.ScoreAsync(It.IsAny<AcousticWakeWordDetectorConfiguration>(), It.IsAny<CancellationToken>()))
            .Returns((AcousticWakeWordDetectorConfiguration _, CancellationToken _) => EmptyFrames());

        var (context, _) = CreateContext(speechClient, scorer.Object, triggerPolicy.Object);

        var dispatchedEvents = new List<SpeechAssistantEvent>();
        var outcomeSink = CreateRecordingOutcomeSink(dispatchedEvents);

        var loop = CreateLoop();
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        await loop.RunAsync(CreateWakeRuntimeContext(context), outcomeSink, parameters, cts.Token);

        // Nach Ausfall des akustischen Detektors muss der lexikalische Ersatzpfad die Aktivierung erkennen.
        Assert.IsType<SpeechAssistantWakeWordDetectedEvent>(Assert.Single(dispatchedEvents));
    }

    [Fact]
    public async Task RunAsync_WhenAcousticWakeFollowsAnnouncedOutage_SpeaksRecoveryBeforeReturning()
    {
        var speechClient = new QueuedSpeechInputClient();
        var inventory = new WakeWordInventory(["Okay"], []);
        var parameters = BuildAcousticParameters(inventory);
        var detectorConfiguration = parameters.DetectorConfiguration;
        var scorer = new Mock<IAcousticWakeWordScorer>(MockBehavior.Strict);
        scorer
            .Setup(candidate => candidate.ScoreAsync(detectorConfiguration, It.IsAny<CancellationToken>()))
            .Returns(EmptyFrames());
        var trigger = new Mock<IAcousticWakeWordTriggerPolicy>(MockBehavior.Strict);
        trigger
            .Setup(candidate => candidate.DetectAsync(
                detectorConfiguration,
                It.IsAny<IAsyncEnumerable<AcousticWakeWordScoreFrame>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AcousticWakeWordEvidence("acoustic.okay", 0.95, new SampleCursor(42)));
        var (context, _) = CreateContext(speechClient, scorer.Object, trigger.Object);
        var textToSpeech = new RecordingTextToSpeechPlayer();
        var guidance = CreateMicrophoneGuidance(unavailableThreshold: 1);
        var gate = CreateMicGate();
        gate.RecordUnavailable();
        gate.RecordAnnouncementSpoken();
        var dispatchedEvents = new List<SpeechAssistantEvent>();
        var loop = CreateLoop(microphoneAvailabilityGate: gate);

        await loop.RunAsync(
            CreateWakeRuntimeContext(context, guidance, textToSpeech),
            CreateRecordingOutcomeSink(dispatchedEvents),
            parameters,
            CancellationToken.None);

        Assert.Equal("Mikrofon wieder verfuegbar.", Assert.Single(textToSpeech.Calls).Text);
        Assert.IsType<SpeechAssistantWakeWordDetectedEvent>(Assert.Single(dispatchedEvents));
    }

    private static async IAsyncEnumerable<AcousticWakeWordScoreFrame> EmptyFrames()
    {
        await Task.CompletedTask;
        yield break;
    }
}
