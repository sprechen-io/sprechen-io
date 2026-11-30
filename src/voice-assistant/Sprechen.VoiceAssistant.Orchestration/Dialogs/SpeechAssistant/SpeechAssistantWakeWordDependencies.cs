namespace Sprechen.VoiceAssistant.Orchestration.Dialogs.SpeechAssistant;

/// <summary>
/// Dienste für das Aktivierungswort und zugehöriger Laufzeitadapter des Assistenten.
/// </summary>
internal sealed class SpeechAssistantWakeWordDependencies
{
    private readonly IWakeWordProvider _wakeWordProvider;
    private readonly IAcousticWakeWordDetectorConfigurationResolver _acousticWakeWordDetectorConfigurationResolver;
    private readonly IAcousticWakeWordScorer _acousticWakeWordScorer;
    private readonly IAcousticWakeWordTriggerPolicy _acousticWakeWordTriggerPolicy;

    public SpeechAssistantWakeWordDependencies(
        SpeechAssistantWakeWordInteractionDependencies interactionServices,
        SpeechAssistantWakeWordRuntime runtime,
        IWakeWordProvider wakeWordProvider,
        IAcousticWakeWordDetectorConfigurationResolver acousticWakeWordDetectorConfigurationResolver,
        IAcousticWakeWordScorer acousticWakeWordScorer,
        IAcousticWakeWordTriggerPolicy acousticWakeWordTriggerPolicy)
    {
        InteractionDependencies = interactionServices ?? throw new ArgumentNullException(nameof(interactionServices));
        _acousticWakeWordScorer = acousticWakeWordScorer ?? throw new ArgumentNullException(nameof(acousticWakeWordScorer));
        _acousticWakeWordTriggerPolicy = acousticWakeWordTriggerPolicy ?? throw new ArgumentNullException(nameof(acousticWakeWordTriggerPolicy));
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
            _acousticWakeWordScorer,
            _acousticWakeWordTriggerPolicy);
}
