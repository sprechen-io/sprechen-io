using Sprechen.Speech.App.Contracts.Dialogs.VoiceInterface;

namespace Sprechen.Speech.Runtime.Tests.Services;

public sealed class SpeechCaptureFailureVoiceResourceCatalogAlignmentTests
{
    [Fact]
    public void EmbeddedVoiceResourceCatalog_ContainsExactlyTheModeledSpeechCaptureFailureResourceIds()
        => FailureVoiceResourceCatalogConformance.AssertResourceIds("speechCapture.failure.", SpeechCaptureFailureResourceIds());

    [Fact]
    public void EmbeddedVoiceResourceCatalog_ContainsNonEmptyLocalizedTextsForModeledSpeechCaptureFailures()
        => FailureVoiceResourceCatalogConformance.AssertLocalizedTexts(SpeechCaptureFailureResourceIds());

    private static IReadOnlyList<string> SpeechCaptureFailureResourceIds() =>
    [
        VoiceInterfaceResourceIds.SpeechCaptureFailureVoiceCommandDialogFailed,
        VoiceInterfaceResourceIds.SpeechCaptureFailureDefault,
        VoiceInterfaceResourceIds.SpeechCaptureFailurePermissionDenied,
        VoiceInterfaceResourceIds.SpeechCaptureFailureMicrophoneUnavailable,
        VoiceInterfaceResourceIds.SpeechCaptureFailureGeneric,
        VoiceInterfaceResourceIds.SpeechCaptureFailureRuleLoopGuardExceeded
    ];
}
