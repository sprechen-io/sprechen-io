using Sprechen.Mda.Contracts.V1.VoiceInterfaces;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class LexicalWakeListenerTestParameters
{
    internal const string IsoCode = "de";
    internal const string CorrelationId = "corr-loop-1";

    internal static LexicalWakeListenerRunParameters BuildOkayParameters(EarconId? activatedEarconId = null)
        => BuildParameters(new WakeWordInventory(["Okay"], []) { ActivatedEarconId = activatedEarconId });

    internal static LexicalWakeListenerRunParameters BuildParameters(WakeWordInventory inventory)
    {
        var profile = CreateDetectorProfile("lexical.okay", WakeWordDetectorOperatingMode.LexicalFallbackOnly);
        var detectorConfiguration = new AcousticWakeWordDetectorConfiguration(
            IsoCode,
            inventory,
            profile,
            RequiresLexicalFallback: true,
            LexicalFallbackReasonCode: "WAKE_DETECTOR_UNAVAILABLE");
        return new LexicalWakeListenerRunParameters(IsoCode, CorrelationId, inventory, detectorConfiguration);
    }

    internal static LexicalWakeListenerRunParameters BuildAcousticParameters(WakeWordInventory inventory)
    {
        var profile = CreateDetectorProfile("acoustic.okay", WakeWordDetectorOperatingMode.AcousticPreferred);
        var configuration = new AcousticWakeWordDetectorConfiguration(
            IsoCode,
            inventory,
            profile,
            RequiresLexicalFallback: false,
            LexicalFallbackReasonCode: string.Empty);
        return new LexicalWakeListenerRunParameters(IsoCode, CorrelationId, inventory, configuration);
    }

    internal static MicrophoneAvailabilityGuidance CreateMicrophoneGuidance(int unavailableThreshold)
        => new(
            text: new(
                "Kein Mikrofon gefunden.",
                "Zugriff blockiert.",
                "Mikrofon technisch nicht verfuegbar.",
                "Mikrofon wieder verfuegbar.",
                IsoCode),
            escalation: new(unavailableThreshold, TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(120)));

    private static WakeWordDetectorProfile CreateDetectorProfile(
        string detectorId,
        WakeWordDetectorOperatingMode mode)
        => new()
        {
            DetectorId = detectorId,
            OperatingMode = mode,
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
                DetectorFailure = "WAKE_DETECTOR_FAILURE",
            },
        };
}
