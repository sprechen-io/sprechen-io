namespace Sprechen.VoiceAssistant.VoiceInteraction.Dialogs.SpeechAssistant;

/// <summary>
/// Wählt nach der Befehlsprüfung den ersten passenden Werteingabeablauf.
/// </summary>
internal sealed class FormVoiceCommandFieldValueTranscriptRouter
{
    private readonly FormVoiceCommandDateComponentTranscriptBranch _dateComponentTranscriptBranch;
    private readonly FormVoiceCommandDigitsTranscriptBranch _digitsTranscriptBranch;
    private readonly FormVoiceCommandSpellingTranscriptBranch _spellingTranscriptBranch;
    private readonly FormVoiceCommandSetTranscriptBranch _setTranscriptBranch;
    private readonly FormVoiceCommandAmbiguityTranscriptBranch _ambiguityTranscriptBranch;

    public FormVoiceCommandFieldValueTranscriptRouter(
        FormVoiceCommandDateComponentTranscriptBranch dateComponentTranscriptBranch,
        FormVoiceCommandDigitsTranscriptBranch digitsTranscriptBranch,
        FormVoiceCommandSpellingTranscriptBranch spellingTranscriptBranch,
        FormVoiceCommandSetTranscriptBranch setTranscriptBranch,
        FormVoiceCommandAmbiguityTranscriptBranch ambiguityTranscriptBranch)
    {
        _dateComponentTranscriptBranch = dateComponentTranscriptBranch ?? throw new ArgumentNullException(nameof(dateComponentTranscriptBranch));
        _digitsTranscriptBranch = digitsTranscriptBranch ?? throw new ArgumentNullException(nameof(digitsTranscriptBranch));
        _spellingTranscriptBranch = spellingTranscriptBranch ?? throw new ArgumentNullException(nameof(spellingTranscriptBranch));
        _setTranscriptBranch = setTranscriptBranch ?? throw new ArgumentNullException(nameof(setTranscriptBranch));
        _ambiguityTranscriptBranch = ambiguityTranscriptBranch ?? throw new ArgumentNullException(nameof(ambiguityTranscriptBranch));
    }

    public async Task<FormVoiceCommandFieldOrchestrationResult> RouteAsync(
        FormVoiceCommandFieldTurnContext turnContext,
        FormVoiceCommandTranscriptInterpretation interpretation,
        int? sttConfidencePercent,
        CancellationToken cancellationToken)
    {
        // Datumsbestandteile haben Vorrang vor der allgemeinen Ziffern- und Buchstabierverarbeitung.
        var dateComponentResult = await _dateComponentTranscriptBranch.TryHandleAsync(
                turnContext, interpretation, sttConfidencePercent, cancellationToken)
            .ConfigureAwait(false);
        if (dateComponentResult is not null)
        {
            return dateComponentResult;
        }

        var digitsResult = await _digitsTranscriptBranch.TryHandleAsync(
                turnContext, interpretation, sttConfidencePercent, cancellationToken)
            .ConfigureAwait(false);
        if (digitsResult is not null)
        {
            return digitsResult;
        }

        var spellingResult = await _spellingTranscriptBranch.TryHandleAsync(
                turnContext, interpretation, sttConfidencePercent, cancellationToken)
            .ConfigureAwait(false);
        if (spellingResult is not null)
        {
            return spellingResult;
        }

        var setResult = await _setTranscriptBranch.TryHandleAsync(
                turnContext, interpretation, sttConfidencePercent, cancellationToken)
            .ConfigureAwait(false);
        if (setResult is not null)
        {
            return setResult;
        }

        return await _ambiguityTranscriptBranch.ResolveAsync(
                turnContext, interpretation, sttConfidencePercent, cancellationToken)
            .ConfigureAwait(false);
    }
}
