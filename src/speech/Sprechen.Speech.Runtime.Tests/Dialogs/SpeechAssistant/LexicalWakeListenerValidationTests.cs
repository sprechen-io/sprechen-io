using Moq;
using Sprechen.Speech.State;
using Sprechen.Mda.Contracts.V1.VoiceInterfaces;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.LexicalWakeListenerTestContext;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.LexicalWakeListenerTestCoordinator;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.LexicalWakeListenerTestOutcomes;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.LexicalWakeListenerTestParameters;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(LexicalWakeListenerCoordinatorTests))]
public sealed class LexicalWakeListenerValidationTests
{
    [Fact]
    public void Constructor_WhenArbitratorIsNull_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new LexicalWakeListenerCoordinator(
            arbitrator: null!,
            CreateValidationAcousticPath(),
            new WakeWordLexicalActivationDispatcher(),
            new WakeWordMissOutcomeHandler(CreateGuidanceGate()),
            CreateGuidanceGate(),
            new ExponentialBackoffPolicy(),
            new ImmediateWakeCaptureRetryPacer(),
            CreateMicGate(),
            new WakeCaptureUnavailableHandler(CreateMicGate())));
    }

    [Fact]
    public void Constructor_WhenAcousticDetectionPathIsNull_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new LexicalWakeListenerCoordinator(
            arbitrator: new WakeWordArbitrator(),
            acousticDetectionPath: null!,
            new WakeWordLexicalActivationDispatcher(),
            new WakeWordMissOutcomeHandler(CreateGuidanceGate()),
            CreateGuidanceGate(),
            new ExponentialBackoffPolicy(),
            new ImmediateWakeCaptureRetryPacer(),
            CreateMicGate(),
            new WakeCaptureUnavailableHandler(CreateMicGate())));
    }

    [Fact]
    public void Constructor_WhenGuidanceGateIsNull_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new LexicalWakeListenerCoordinator(
            arbitrator: new WakeWordArbitrator(),
            CreateValidationAcousticPath(),
            new WakeWordLexicalActivationDispatcher(),
            new WakeWordMissOutcomeHandler(CreateGuidanceGate()),
            guidanceGate: null!,
            new ExponentialBackoffPolicy(),
            new ImmediateWakeCaptureRetryPacer(),
            CreateMicGate(),
            new WakeCaptureUnavailableHandler(CreateMicGate())));
    }

    [Fact]
    public async Task RunAsync_WhenParametersAreNull_ThrowsArgumentNullException()
    {
        var speechClient = new QueuedSpeechInputClient();
        var (context, _) = CreateContext(speechClient);
        var dispatcher = new Mock<IEventDispatcher<SpeechAssistantEvent>>(MockBehavior.Strict);
        var loop = CreateLoop();

        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            loop.RunAsync(CreateWakeRuntimeContext(context), CreateOutcomeSink(dispatcher), parameters: null!, CancellationToken.None).AsTask());
    }

    [Fact]
    public async Task RunAsync_WhenCorrelationIdIsBlank_ThrowsArgumentException()
    {
        var speechClient = new QueuedSpeechInputClient();
        var (context, _) = CreateContext(speechClient);
        var dispatcher = new Mock<IEventDispatcher<SpeechAssistantEvent>>(MockBehavior.Strict);
        var loop = CreateLoop();

        var inventory = new WakeWordInventory(["Okay"], []);
        var profile = new WakeWordDetectorProfile
        {
            DetectorId = "acoustic.okay",
            OperatingMode = WakeWordDetectorOperatingMode.LexicalFallbackOnly,
            ConfidenceThreshold = 0.85,
            RefractoryMs = 1500,
            WarmupMs = 0,
            LookbackMs = 1500,
            EligibilityPolicy = WakeWordDetectorEligibilityPolicy.DefaultInventoryOnly,
            FallbackReasonCodes = new WakeWordDetectorFallbackReasonCodes
            {
                CatalogFallbackOnly = "x",
                OverrideIneligible = "x",
                RecognitionOnlyActivation = "x",
                DetectorUnavailable = "x",
                DetectorWarmup = "x",
                DetectorFailure = "x",
            },
        };
        var detectorConfiguration = new AcousticWakeWordDetectorConfiguration(
            LexicalWakeListenerTestParameters.IsoCode, inventory, profile, RequiresLexicalFallback: true, LexicalFallbackReasonCode: "x");

        var parameters = new LexicalWakeListenerRunParameters(
            LexicalWakeListenerTestParameters.IsoCode,
            CorrelationId: "   ",
            inventory,
            detectorConfiguration);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            loop.RunAsync(CreateWakeRuntimeContext(context), CreateOutcomeSink(dispatcher), parameters, CancellationToken.None).AsTask());
    }

    private static WakeAcousticDetectionPath CreateValidationAcousticPath()
        => new(
            new WakeWordArbitrator(),
            new AcousticWakeWordDetectorConfigurationResolver(new FirstProfileSelector()),
            new WakeListeningFallbackStatePublisher(),
            new WakeCaptureUnavailableHandler(CreateMicGate()));
}
