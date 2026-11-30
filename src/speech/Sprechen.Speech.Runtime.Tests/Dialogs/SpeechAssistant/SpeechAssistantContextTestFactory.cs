using Microsoft.Extensions.Logging;
using Moq;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class SpeechAssistantContextTestFactory
{
    public static SpeechAssistantContext Create(
        ISpeechInteractionSignals speechInteractionSignals,
        SpeechAssistantSetupDependencies setup,
        SpeechAssistantTestCapture capture,
        SpeechAssistantPlaybackDependencies playback,
        WakeWordDetectionDependencies wakeDetection,
        SpeechAssistantDialogDependencies dialogs,
        SpeechAssistantTestDiagnostics diagnostics)
    {
        var trace = diagnostics.Trace ?? NullSpeechAssistantTrace.Instance;
        var wake = SpeechAssistantWakeWordTestFixture.Create(capture, wakeDetection, trace);
        return new SpeechAssistantContext(
            new SpeechAssistantInteractionDependencies(
                speechInteractionSignals,
                new SpeechAssistantCaptureDependencies(
                    capture.CaptureClient,
                    capture.RecognitionClient,
                    capture.RecordingIndicator ?? speechInteractionSignals,
                    speechRecognitionWorker: new SpeechRecognitionWorker(capture.RecognitionClient)),
                wake,
                playback,
                trace,
                diagnostics.Logger),
            setup,
            dialogs,
            Mock.Of<IEvaluationSessionTelemetry>());
    }

    public static WakeWordDetectionDependencies CreateWakeDetection(IWakeWordProvider wakeWordProvider)
        => new(
            wakeWordProvider,
            acousticWakeWordScorer: new UnavailableAcousticWakeWordScorer(),
            acousticWakeWordTriggerPolicy: new ThresholdAcousticWakeWordTriggerPolicy(),
            detectorConfigurationResolver: new AcousticWakeWordDetectorConfigurationResolver(new FirstProfileSelector()));

    public static SpeechAssistantSetupDependencies CreateSetup(
        IUserLanguageState userLanguageState,
        IUserLanguageSettingsWorkflow userLanguageSettingsWorkflow,
        IFormsCatalogDataClient? formsCatalogDataClient = null,
        IStudyTelemetryContext? studyTelemetryContext = null,
        IOperationalProbeSession? operationalProbeSession = null)
        => new(
            userLanguageState,
            userLanguageSettingsWorkflow,
            new Sprechen.VoiceAssistant.Services.VoiceCommandCatalogCancelVocabulary(),
            StudyDirectEntryTestFixture.Create(formsCatalogDataClient, operationalProbeSession, studyTelemetryContext));

    public static SpeechAssistantDialogDependencies CreateDialogs(
        IFormsCatalogDialog formsCatalogDialog,
        IFormSelectionDialog formSelectionDialog,
        IVoiceCommandDialog voiceCommandDialog)
        => new(
            formsCatalogDialog,
            formSelectionDialog,
            voiceCommandDialog,
            Mock.Of<IFormSilentInputTransaction>(),
            new SpeechAssistantFormSurfaceStore(),
            Mock.Of<ISpeechAssistantFormSurfaceState>());
}

internal sealed record SpeechAssistantTestCapture(
    ISpeechCaptureClient CaptureClient,
    IModeAwareSpeechCaptureClient? ModeAwareCaptureClient,
    ISpeechRecognitionClient RecognitionClient,
    ISpeechCaptureRecordingIndicator? RecordingIndicator = null,
    SpeechSampleRing? SampleRing = null,
    IContinuousSegmentStreamSource? SegmentSource = null);

internal sealed record SpeechAssistantTestDiagnostics(
    ILogger<ISpeechAssistantService> Logger,
    ISpeechAssistantTrace? Trace = null);
