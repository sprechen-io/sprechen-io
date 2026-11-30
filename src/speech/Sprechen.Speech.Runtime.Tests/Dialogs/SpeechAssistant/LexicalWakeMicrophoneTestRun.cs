using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.LexicalWakeListenerTestContext;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.LexicalWakeListenerTestCoordinator;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.LexicalWakeListenerTestOutcomes;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.LexicalWakeListenerTestParameters;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal sealed class LexicalWakeMicrophoneTestRun(
    ISpeechInputClient speechClient,
    IContinuousSegmentStreamSource segmentSource,
    int unavailableThreshold)
{
    private readonly SpeechAssistantContext _context = CreateContinuousCaptureContext(speechClient, segmentSource);
    private readonly MicrophoneAvailabilityGuidance _guidance = CreateMicrophoneGuidance(unavailableThreshold);

    public List<SpeechAssistantEvent> DispatchedEvents { get; } = [];

    public ValueTask RunAsync(
        ITextToSpeechPlayer textToSpeech,
        RecordingWakeCaptureRetryPacer pacer,
        CancellationToken cancellationToken)
    {
        var loop = CreateLoop(captureRetryPacer: pacer, microphoneAvailabilityGate: CreateMicGate());
        return loop.RunAsync(
            CreateWakeRuntimeContext(_context, _guidance, textToSpeech),
            CreateRecordingOutcomeSink(DispatchedEvents),
            BuildParameters(new WakeWordInventory(["Okay"], [])),
            cancellationToken);
    }
}
