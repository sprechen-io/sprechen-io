using Sprechen.Mda.Contracts.V1.VoiceInterfaces;
using Moq;
using Sprechen.Proto;
using Sprechen.Speech.State;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.WakeWordEffectScenario;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(ListenForWakeWordEffectTests))]
public sealed class ListenForWakeWordEffectAcousticTests
{
    [Fact]
    public async Task ExecuteAsync_WhenAcousticDetectionSucceeds_DispatchesAcousticWakeWordWithoutSpeechToText()
    {
        var speechClient = new Mock<ISpeechInputClient>(MockBehavior.Strict);
        var wakeWordInventory = new WakeWordInventory(["Okay"], []);
        var wakeWordProvider = new Mock<IWakeWordProvider>(MockBehavior.Strict);
        wakeWordProvider
            .Setup(provider => provider.GetWakeWordInventoryAsync("de", It.IsAny<CancellationToken>()))
            .ReturnsAsync(wakeWordInventory);

        var detector = new AcousticWakeWordEffectDetector(wakeWordInventory);
        var context = new WakeWordEffectScenario(speechClient.Object, wakeWordProvider.Object)
            .CreateContext(acousticDetector: detector);

        SpeechAssistantEvent? dispatchedEvent = null;
        var dispatcher = RecordDispatch((@event, _) => dispatchedEvent = @event);

        var effect = new ListenForWakeWordEffect("de");
        await effect.ExecuteAsync(context, dispatcher.Object, CancellationToken.None);

        var wakeEvent = Assert.IsType<SpeechAssistantWakeWordDetectedEvent>(dispatchedEvent);
        Assert.Equal(SpeechAssistantWakeWordEvidenceSource.AcousticDetector, wakeEvent.Source);
        Assert.Equal(string.Empty, wakeEvent.Transcript);
        Assert.False(wakeEvent.HasCommandText);
        Assert.Equal("acoustic.okay", wakeEvent.DetectorId);
        Assert.Equal(0.91d, wakeEvent.ConfidenceScore);
        Assert.Equal(42L, wakeEvent.Cursor.SampleIndex);
        speechClient.VerifyNoOtherCalls();
        wakeWordProvider.VerifyAll();
        detector.ConfigurationResolver.VerifyAll();
        detector.Scorer.VerifyAll();
    }
}

internal sealed class AcousticWakeWordEffectDetector
{
    internal AcousticWakeWordEffectDetector(WakeWordInventory wakeWordInventory)
    {
        ConfigurationResolver = new Mock<IAcousticWakeWordDetectorConfigurationResolver>(MockBehavior.Strict);
        ConfigurationResolver
            .Setup(provider => provider.ResolveAsync("de", wakeWordInventory, It.IsAny<CancellationToken>()))
            .Returns(new ValueTask<AcousticWakeWordDetectorConfiguration>(
                new AcousticWakeWordDetectorConfiguration(
                    "de",
                    wakeWordInventory,
                    new WakeWordDetectorProfile
                    {
                        DetectorId = "acoustic.okay",
                        OperatingMode = WakeWordDetectorOperatingMode.AcousticPreferred,
                        ConfidenceThreshold = 0.85,
                        RefractoryMs = 1500,
                        WarmupMs = 0,
                        LookbackMs = 1500,
                        EligibilityPolicy = WakeWordDetectorEligibilityPolicy.DefaultInventoryOnly,
                        FallbackReasonCodes = new WakeWordDetectorFallbackReasonCodes
                        {
                            CatalogFallbackOnly = "WAKE_DETECTOR_CATALOG_FALLBACK_ONLY",
                            OverrideIneligible = "WAKE_DETECTOR_OVERRIDE_INELIGIBLE",
                            RecognitionOnlyActivation = "WAKE_DETECTOR_RECOGNITION_ONLY_ACTIVATION",
                            DetectorUnavailable = "WAKE_DETECTOR_UNAVAILABLE",
                            DetectorWarmup = "WAKE_DETECTOR_WARMUP",
                            DetectorFailure = "WAKE_DETECTOR_FAILURE"
                        }
                    },
                    RequiresLexicalFallback: false,
                    LexicalFallbackReasonCode: string.Empty)));

        Scorer = new Mock<IAcousticWakeWordScorer>(MockBehavior.Strict);
        Scorer
            .Setup(owner => owner.ScoreAsync(It.IsAny<AcousticWakeWordDetectorConfiguration>(), It.IsAny<CancellationToken>()))
            .Returns((AcousticWakeWordDetectorConfiguration _, CancellationToken _) => GetFrames());
    }

    internal Mock<IAcousticWakeWordDetectorConfigurationResolver> ConfigurationResolver { get; }
    internal Mock<IAcousticWakeWordScorer> Scorer { get; }

    private static async IAsyncEnumerable<AcousticWakeWordScoreFrame> GetFrames()
    {
        yield return new AcousticWakeWordScoreFrame(
            "acoustic.okay",
            0.91d,
            new SampleCursor(42),
            DateTimeOffset.UtcNow);
        await Task.CompletedTask;
    }
}
