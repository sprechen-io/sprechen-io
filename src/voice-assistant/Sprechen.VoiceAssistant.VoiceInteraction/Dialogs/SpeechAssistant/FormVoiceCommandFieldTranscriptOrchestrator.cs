
namespace Sprechen.VoiceAssistant.VoiceInteraction.Dialogs.SpeechAssistant;

/// <summary>
/// Ordnet Verfügbarkeitsprüfung, Aufnahme, Befehle und besondere Eingabeabläufe. Abgelehnte Werteingabe erhält einen getrennten Navigations- beziehungsweise Befehlsweg.
/// </summary>
internal sealed class FormVoiceCommandFieldTranscriptOrchestrator
{
    private readonly FormVoiceCommandFieldTranscriptCapture _transcriptCapture;
    private readonly FormVoiceCommandTranscriptInterpretationService _transcriptInterpretationService;
    private readonly ParsedCommandBranch _parsedCommandBranch;
    private readonly FormVoiceCommandFieldEntryDependencies _fieldEntryDependencies;
    private readonly FormVoiceCommandFieldValueTranscriptRouter _fieldValueTranscriptRouter;

    public FormVoiceCommandFieldTranscriptOrchestrator(
        FormVoiceCommandFieldTranscriptCapture transcriptCapture,
        FormVoiceCommandTranscriptInterpretationService transcriptInterpretationService,
        ParsedCommandBranch parsedCommandBranch,
        FormVoiceCommandFieldEntryDependencies fieldEntryDependencies,
        FormVoiceCommandFieldValueTranscriptRouter fieldValueTranscriptRouter)
    {
        _transcriptCapture = transcriptCapture ?? throw new ArgumentNullException(nameof(transcriptCapture));
        _transcriptInterpretationService = transcriptInterpretationService ?? throw new ArgumentNullException(nameof(transcriptInterpretationService));
        _parsedCommandBranch = parsedCommandBranch ?? throw new ArgumentNullException(nameof(parsedCommandBranch));
        _fieldEntryDependencies = fieldEntryDependencies ?? throw new ArgumentNullException(nameof(fieldEntryDependencies));
        _fieldValueTranscriptRouter = fieldValueTranscriptRouter ?? throw new ArgumentNullException(nameof(fieldValueTranscriptRouter));
    }

    public async Task<FormVoiceCommandFieldOrchestrationResult> OrchestrateAsync(
        FormVoiceCommandFieldTurnContext turnContext,
        InputMode expectedInputMode,
        bool announceReadOnlyFieldGroupContent,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(turnContext);

        // Vor der Werteingabe die Feldverfügbarkeit prüfen. Ist die Eingabe
        // gesperrt, die Ablehnung behandeln und gegebenenfalls auf Befehle warten.
        var preCaptureDenial = await _fieldEntryDependencies.InputAvailabilityGuard.EvaluateAsync(
                turnContext,
                expectedInputMode,
                cancellationToken)
            .ConfigureAwait(false);
        if (preCaptureDenial is not null)
        {
            await _fieldEntryDependencies.ReadOnlyFieldSpeaker.AnnounceFieldGroupReadOnlyFieldsAsync(
                    turnContext, announceReadOnlyFieldGroupContent, cancellationToken)
                .ConfigureAwait(false);
            return await HandleDeniedTurnAsync(
                    turnContext,
                    preCaptureDenial,
                    cancellationToken)
                .ConfigureAwait(false);
        }

        turnContext = turnContext with
        {
            FieldEntryPrompt = await _fieldEntryDependencies.ReadOnlyFieldSpeaker.ComposeFieldEntryPromptAsync(
                    turnContext, announceReadOnlyFieldGroupContent, cancellationToken)
                .ConfigureAwait(false)
        };
        var capture = await _transcriptCapture.CaptureAsync(turnContext, expectedInputMode, cancellationToken)
            .ConfigureAwait(false);
        if (capture.HasFinalResult)
        {
            return capture.FinalResult!;
        }

        turnContext.StateTracker.BeginInterpretation();

        var interpretation = _transcriptInterpretationService.Interpret(
            turnContext.Context,
            turnContext.Field,
            expectedInputMode,
            capture.RequiredTranscript);

        // Bei wörtlicher Erfassung das Transkript direkt als Eingabe weitergeben,
        // sofern die Befehlsprüfung keine Ausführung verlangt.
        if (interpretation.IsLiteralMode && !interpretation.ShouldExecuteParsedCommand)
        {
            return FormVoiceCommandFieldOrchestrationResult.ContinueWithTranscript(
                interpretation.InputTranscript,
                ambiguityTelemetry: null,
                capture.SttConfidencePercent);
        }

        var parsedCommandResult = await _parsedCommandBranch.TryHandleAsync(
                turnContext,
                interpretation,
                capture.SttConfidencePercent,
                cancellationToken)
            .ConfigureAwait(false);
        if (parsedCommandResult is not null)
        {
            return parsedCommandResult;
        }

        return await _fieldValueTranscriptRouter.RouteAsync(
                turnContext,
                interpretation,
                capture.SttConfidencePercent,
                cancellationToken)
            .ConfigureAwait(false);
    }

    // Die erste Ablehnung für diesen Feldzustand vor der Ansage markieren.
    // Tastaturfelder warten auf einen Befehl. Bei Datenschutzablehnung zunächst
    // das nächste Feld versuchen. Scheitert der Wechsel, ebenfalls eine
    // Befehlsaufnahme öffnen. Bei erneutem Eintritt eine neutrale Warteansage verwenden.
    private async Task<FormVoiceCommandFieldOrchestrationResult> HandleDeniedTurnAsync(
        FormVoiceCommandFieldTurnContext turnContext,
        FormVoiceCommandPreCaptureDenial denial,
        CancellationToken cancellationToken)
    {
        var keyboardModeActive = string.Equals(
            denial.IssueCode,
            FormVoiceCommandFieldErrorCodes.KeyboardModeActive,
            StringComparison.Ordinal);
        var alreadyAnnounced = await turnContext.Interpreter
            .HasDeniedFieldTurnAnnouncementAsync()
            .ConfigureAwait(false);

        if (!alreadyAnnounced)
        {
            await _fieldEntryDependencies.InputAvailabilityGuard.TrackDenialAsync(turnContext, denial).ConfigureAwait(false);
            await turnContext.Interpreter.RecordDeniedFieldTurnAnnouncementAsync().ConfigureAwait(false);
        }

        string parkPrompt;
        if (keyboardModeActive && !alreadyAnnounced)
        {
            parkPrompt = denial.Prompt;
        }
        else
        {
            if (!alreadyAnnounced)
            {
                // Nach der Datenschutzansage zuerst den Fokuswechsel versuchen.
                // Nur ohne erfolgreichen Wechsel hier die Befehlsaufnahme öffnen.
                await _fieldEntryDependencies.InputAvailabilityGuard.AnnounceDenialAsync(
                        turnContext,
                        denial,
                        cancellationToken)
                    .ConfigureAwait(false);
                if (await turnContext.Interpreter.TryMoveFocusNextAsync().ConfigureAwait(false))
                {
                    return FormVoiceCommandFieldOrchestrationResult.Completed(
                        FormVoiceCommandFieldHandlingResult.Continue());
                }
            }

            parkPrompt = FormInputFeedbackPromptBuilder.GetCommandParkWaitingPrompt(
                turnContext.Context.Contract,
                turnContext.Context.IsoCode,
                turnContext.Context.VoiceSettings.GetPolitenessLevel());
        }

        var parkTranscript = await _fieldEntryDependencies.ConfirmationTranscriptCapture.CaptureAsync(
                turnContext.Context,
                turnContext.Session,
                turnContext.StateTracker,
                parkPrompt,
                cancellationToken,
                onStartListening: turnContext.StateTracker.BeginListening)
            .ConfigureAwait(false);

        if (!string.IsNullOrWhiteSpace(parkTranscript))
        {
            turnContext.StateTracker.BeginInterpretation();
            var interpretation = _transcriptInterpretationService.Interpret(
                turnContext.Context,
                turnContext.Field,
                InputMode.Voice,
                parkTranscript);
            var commandResult = await _parsedCommandBranch.TryHandleAsync(
                    turnContext,
                    interpretation,
                    sttConfidencePercent: null,
                    cancellationToken)
                .ConfigureAwait(false);
            if (commandResult is not null)
            {
                return commandResult;
            }
        }

        _ = await turnContext.Interpreter.TryMoveFocusNextAsync().ConfigureAwait(false);
        return FormVoiceCommandFieldOrchestrationResult.Completed(FormVoiceCommandFieldHandlingResult.Continue());
    }
}
