namespace Sprechen.VoiceAssistant.Orchestration.Dialogs.SpeechAssistant;

/// <summary>
/// Dienste für das Aktivierungswort und zugehöriger Laufzeitadapter des Assistenten.
/// </summary>
internal sealed class SpeechAssistantWakeWordDependencies
{
    private readonly IWakeWordProvider _wakeWordProvider;
    private readonly IAcousticWakeWordDetectorConfigurationResolver _acousticWakeWordDetectorConfigurationResolver;

    public SpeechAssistantWakeWordDependencies(
        SpeechAssistantWakeWordInteractionDependencies interactionServices,
        SpeechAssistantWakeWordRuntime runtime,
        IWakeWordProvider wakeWordProvider,
        IAcousticWakeWordDetectorConfigurationResolver acousticWakeWordDetectorConfigurationResolver)
    {
        InteractionDependencies = interactionServices ?? throw new ArgumentNullException(nameof(interactionServices));
        Runtime = runtime ?? throw new ArgumentNullException(nameof(runtime));
        _wakeWordProvider = wakeWordProvider ?? throw new ArgumentNullException(nameof(wakeWordProvider));
        _acousticWakeWordDetectorConfigurationResolver = acousticWakeWordDetectorConfigurationResolver
            ?? throw new ArgumentNullException(nameof(acousticWakeWordDetectorConfigurationResolver));
    }

    public SpeechAssistantWakeWordInteractionDependencies InteractionDependencies { get; }

    public SpeechAssistantWakeWordRuntime Runtime { get; }

    public WakeWordDetectionDependencies CreateDetectionDependencies()
        => new(
            _wakeWordProvider,
            _acousticWakeWordDetectorConfigurationResolver,
            InteractionDependencies.AcousticWakeWordScorer,
            InteractionDependencies.AcousticWakeWordTriggerPolicy);
}
