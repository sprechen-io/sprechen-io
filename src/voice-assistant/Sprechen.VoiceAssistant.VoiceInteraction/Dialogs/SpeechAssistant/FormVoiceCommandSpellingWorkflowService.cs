namespace Sprechen.VoiceAssistant.VoiceInteraction.Dialogs.SpeechAssistant;

/// <summary>
/// Erfasst einen buchstabierten Wert in mehreren Aufnahmen. Pro Aufruf
/// entsteht eine neue <see cref="SpellingAccumulationStrategy"/> mit eigenem
/// Puffer. <see cref="SpellingBlockReadback"/> berücksichtigt die Vorleseregeln
/// des Felds. <see cref="CharacterAccumulationWorkflowDriver"/> steuert
/// Aufnahme, Fortsetzung, Fehlerbehandlung und Abschluss.
/// </summary>
internal sealed class FormVoiceCommandSpellingWorkflowService
{
    private readonly CharacterAccumulationWorkflowDriver _driver;
    private readonly CharacterAccumulationAnchoredCommandFlow _anchoredCommandFlow;
    private readonly SpellingAccumulationStrategyFactory _strategyFactory;
    private readonly IDialogDecisionSink _decisionSink;

    public FormVoiceCommandSpellingWorkflowService(
        CharacterAccumulationWorkflowDriver driver,
        CharacterAccumulationAnchoredCommandFlow anchoredCommandFlow,
        SpellingAccumulationStrategyFactory strategyFactory,
        IDialogDecisionSink? decisionSink = null)
    {
        _driver = driver ?? throw new ArgumentNullException(nameof(driver));
        _anchoredCommandFlow = anchoredCommandFlow ?? throw new ArgumentNullException(nameof(anchoredCommandFlow));
        _strategyFactory = strategyFactory ?? throw new ArgumentNullException(nameof(strategyFactory));
        _decisionSink = decisionSink ?? NullDialogDecisionSink.Instance;
    }

    public async Task<CharacterAccumulationResult> CaptureSpellingTranscriptAsync(
        FormVoiceCommandFieldTurnContext turnContext,
        string initialTranscript,
        int? initialConfidencePercent,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(turnContext);

        var spellOutAllowed = await turnContext.PrivacyReadbackPolicy
            .IsSpellOutAllowedInConfirmationAsync(turnContext.Field.VariableId)
            .ConfigureAwait(false);
        var strategy = _strategyFactory.Create(
            turnContext.PrivacyReadbackPolicy,
            spellOutAllowed,
            _decisionSink,
            initialConfidencePercent);

        return await _driver.RunAsync(
            strategy,
            new CharacterAccumulationContext(
                turnContext.Context,
                turnContext.Interpreter,
                turnContext.Field,
                turnContext.Session,
                turnContext.StateTracker,
                turnContext.AutoHelp,
                turnContext.Escalation,
                _anchoredCommandFlow),
            initialTranscript,
            cancellationToken).ConfigureAwait(false);
    }
}
