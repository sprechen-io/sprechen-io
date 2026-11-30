using Sprechen.Speech.App.Contracts.Dialogs.VoiceInterface;

namespace Sprechen.Speech.Runtime.Tests.Services;

public sealed class TranscriptSpeakingFailureVoiceResourceCatalogAlignmentTests
{
    [Fact]
    public void EmbeddedVoiceResourceCatalog_ContainsExactlyTheModeledTranscriptSpeakingFailureResourceIds()
        => FailureVoiceResourceCatalogConformance.AssertResourceIds("speechCapture.transcriptSpeaking.", TranscriptSpeakingFailureResourceIds());

    [Fact]
    public void EmbeddedVoiceResourceCatalog_ContainsNonEmptyLocalizedTextsForModeledTranscriptSpeakingFailures()
        => FailureVoiceResourceCatalogConformance.AssertLocalizedTexts(TranscriptSpeakingFailureResourceIds());

    private static IReadOnlyList<string> TranscriptSpeakingFailureResourceIds() =>
    [
        VoiceInterfaceResourceIds.SpeechCaptureTranscriptSpeakingFailed,
        VoiceInterfaceResourceIds.SpeechCaptureTranscriptSpeakingConfigurationFailed,
        VoiceInterfaceResourceIds.SpeechCaptureTranscriptSpeakingLanguageUnavailable,
        VoiceInterfaceResourceIds.SpeechCaptureTranscriptSpeakingAudioOutputUnsupported,
        VoiceInterfaceResourceIds.SpeechCaptureTranscriptSpeakingRateLimited
    ];
}
