using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Sprechen.Speech.State;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class LexicalWakeListenerTestContext
{
    internal static (SpeechAssistantContext Context, RecordingSpeechAssistantTrace Trace) CreateContext(
        QueuedSpeechInputClient speechClient,
        IAcousticWakeWordScorer? scorer = null,
        IAcousticWakeWordTriggerPolicy? triggerPolicy = null,
        IEarconPlayer? earconPlayer = null)
    {
        var trace = new RecordingSpeechAssistantTrace();
        var context = CreateAssistantContext(speechClient, trace, scorer, triggerPolicy, earconPlayer);
        return (context, trace);
    }

    internal static SpeechAssistantContext CreateContinuousCaptureContext(
        ISpeechInputClient speechClient,
        IContinuousSegmentStreamSource segmentSource)
        => CreateAssistantContext(speechClient, segmentSource: segmentSource);

    internal static CapturedSpeechAudio CreatePcmAudio(params byte[] samples)
        => new(SpeechAudioMimeType.Pcm, [samples]);

    private static SpeechAssistantContext CreateAssistantContext(
        ISpeechInputClient speechClient,
        ISpeechAssistantTrace? trace = null,
        IAcousticWakeWordScorer? scorer = null,
        IAcousticWakeWordTriggerPolicy? triggerPolicy = null,
        IEarconPlayer? earconPlayer = null,
        IContinuousSegmentStreamSource? segmentSource = null)
    {
        return SpeechAssistantContextTestFactory.Create(
            new NoOpClientMessageBus().Signals,
            new UserLanguageState(),
            Mock.Of<IUserLanguageSettingsWorkflow>(),
            speechClient,
            ModeAwareSpeechCapture.Required(speechClient),
            speechClient,
            scorer ?? new UnavailableAcousticWakeWordScorer(),
            triggerPolicy ?? new ThresholdAcousticWakeWordTriggerPolicy(),
            new NoOpTextToSpeechPlayer(),
            earconPlayer ?? new NoOpEarconPlayer(),
            new FixedWakeWordProvider(["Okay"]),
            new AcousticWakeWordDetectorConfigurationResolver(new FirstProfileSelector()),
            new NoOpFormsCatalogDialog(),
            new NoOpFormSelectionDialog(),
            new NoOpVoiceCommandDialog(),
            NullLogger<SpeechAssistantService>.Instance,
            speechAssistantTrace: trace,
            ContinuousSegmentStreamSource: segmentSource);
    }
}
