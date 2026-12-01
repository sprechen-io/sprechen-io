using Sprechen.Mda.Contracts.V1.VoiceInterfaces;

namespace Sprechen.Speech.Runtime.Tests.TestDoubles;

internal static class AcousticWakeWordConfigurationTestData
{
    internal static AcousticWakeWordDetectorConfiguration Create(string isoCode, WakeWordInventory inventory)
    {
        var profile = new WakeWordDetectorProfile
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
                DetectorFailure = "WAKE_DETECTOR_FAILURE",
            },
        };

        return new AcousticWakeWordDetectorConfiguration(
            LanguageCode: isoCode,
            WakeWordInventory: inventory,
            DetectorProfile: profile,
            RequiresLexicalFallback: false,
            LexicalFallbackReasonCode: string.Empty);
    }
}
