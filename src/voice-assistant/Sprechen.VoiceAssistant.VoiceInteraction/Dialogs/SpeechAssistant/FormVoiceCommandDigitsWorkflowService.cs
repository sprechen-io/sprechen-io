namespace Sprechen.VoiceAssistant.VoiceInteraction.Dialogs.SpeechAssistant;

/// <summary>
/// Erfasst einen Ziffernwert in mehreren Aufnahmen. Pro Aufruf entsteht eine
/// neue <see cref="DigitsAccumulationStrategy"/> mit eigenem Puffer.
/// <see cref="CharacterAccumulationWorkflowDriver"/> steuert die gemeinsame
/// Schleife für Aufnahme, Fortsetzung und Abschluss.
/// </summary>
internal sealed class FormVoiceCommandDigitsWorkflowService(
    CharacterAccumulationWorkflowDriver driver,
    CharacterAccumulationAnchoredCommandFlow anchoredCommandFlow,
    DigitsAccumulationStrategyFactory strategyFactory)
{
    private readonly CharacterAccumulationWorkflowDriver _driver = driver ?? throw new ArgumentNullException(nameof(driver));
    private readonly CharacterAccumulationAnchoredCommandFlow _anchoredCommandFlow = anchoredCommandFlow ?? throw new ArgumentNullException(nameof(anchoredCommandFlow));
    private readonly DigitsAccumulationStrategyFactory _strategyFactory = strategyFactory ?? throw new ArgumentNullException(nameof(strategyFactory));

    public Task<CharacterAccumulationResult> CaptureDigitsTranscriptAsync(
        FormVoiceCommandFieldTurnContext turnContext,
        string initialTranscript,
        int? initialConfidencePercent,
        CancellationToken cancellationToken)
        => _driver.RunAsync(
            _strategyFactory.Create(initialConfidencePercent),
            new CharacterAccumulationContext(turnContext, _anchoredCommandFlow),
            initialTranscript,
            cancellationToken);
}
