namespace Sprechen.VoiceAssistant.VoiceInteraction.Dialogs.SpeechAssistant;

/// <summary>
/// Erfasst eine Mehrfachauswahl in mehreren Aufnahmen. Pro Aufruf entsteht
/// eine neue <see cref="SetAccumulationStrategy"/> mit eigenem Auswahlpuffer.
/// <see cref="CharacterAccumulationWorkflowDriver"/> steuert die gemeinsame
/// Schleife für Aufnahme, Fortsetzung und Abschluss. Weitere Optionen
/// werden der bisherigen Auswahl hinzugefügt.
/// </summary>
internal sealed class FormVoiceCommandSetWorkflowService(
    CharacterAccumulationWorkflowDriver driver,
    CharacterAccumulationAnchoredCommandFlow anchoredCommandFlow,
    SetAccumulationStrategyFactory strategyFactory)
{
    private readonly CharacterAccumulationWorkflowDriver _driver = driver ?? throw new ArgumentNullException(nameof(driver));
    private readonly CharacterAccumulationAnchoredCommandFlow _anchoredCommandFlow = anchoredCommandFlow ?? throw new ArgumentNullException(nameof(anchoredCommandFlow));
    private readonly SetAccumulationStrategyFactory _strategyFactory = strategyFactory ?? throw new ArgumentNullException(nameof(strategyFactory));

    public Task<CharacterAccumulationResult> CaptureSetTranscriptAsync(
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
