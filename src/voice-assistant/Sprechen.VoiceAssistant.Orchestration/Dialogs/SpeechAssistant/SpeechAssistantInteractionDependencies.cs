using Microsoft.Extensions.Logging;
using Sprechen.Speech.App.Contracts.Services;

namespace Sprechen.VoiceAssistant.Orchestration.Dialogs.SpeechAssistant;

/// <summary>
/// Bündelt Aufnahme, Aktivierung, Wiedergabe und Diagnostik für die Effekte des Assistenten.
/// </summary>
internal sealed class SpeechAssistantInteractionDependencies
{
    public SpeechAssistantInteractionDependencies(
        ISpeechInteractionSignals speechInteractionSignals,
        SpeechAssistantCaptureDependencies capture,
        SpeechAssistantWakeWordDependencies wakeWordServices,
        SpeechAssistantPlaybackDependencies playback,
        ISpeechAssistantTrace speechAssistantTrace,
        ILogger<ISpeechAssistantService> logger)
    {
        SpeechInteractionSignals = speechInteractionSignals ?? throw new ArgumentNullException(nameof(speechInteractionSignals));
        Capture = capture ?? throw new ArgumentNullException(nameof(capture));
        WakeWordDependencies = wakeWordServices ?? throw new ArgumentNullException(nameof(wakeWordServices));
        Playback = playback ?? throw new ArgumentNullException(nameof(playback));
        SpeechAssistantTrace = speechAssistantTrace ?? throw new ArgumentNullException(nameof(speechAssistantTrace));
        Logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public ISpeechInteractionSignals SpeechInteractionSignals { get; }

    public SpeechAssistantCaptureDependencies Capture { get; }

    public ISpeechCaptureClient SpeechCaptureClient => Capture.SpeechCaptureClient;

    public SpeechAssistantWakeWordDependencies WakeWordDependencies { get; }

    public SpeechAssistantWakeWordRuntime WakeWordRuntime => WakeWordDependencies.Runtime;

    public SpeechAssistantPlaybackDependencies Playback { get; }

    public ITextToSpeechPlayer TextToSpeechPlayer => Playback.TextToSpeechPlayer;

    public IEarconPlayer EarconPlayer => Playback.EarconPlayer;

    public ISpeechAssistantTrace SpeechAssistantTrace { get; }

    public ILogger<ISpeechAssistantService> Logger { get; }
}
