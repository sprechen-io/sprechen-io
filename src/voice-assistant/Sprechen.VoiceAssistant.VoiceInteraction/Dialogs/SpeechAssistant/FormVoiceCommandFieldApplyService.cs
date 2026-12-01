using Sprechen.Mda.Contracts.V1.Telemetry;

namespace Sprechen.VoiceAssistant.VoiceInteraction.Dialogs.SpeechAssistant;

/// <summary>
/// Verarbeitet ein Transkript oder einen bereits zusammengesetzten Wert für
/// das fokussierte Feld. Prüft Erkennungsvertrauen, übernimmt und validiert
/// den Wert und bietet gegebenenfalls Korrekturen oder weitere Feldwerte an.
/// Anschließend folgt die Feldbestätigung.
/// </summary>
internal sealed class FormVoiceCommandFieldApplyService
{
    private readonly IEvaluationFormTelemetry _formTelemetry;
    private readonly IEvaluationCommandTelemetry _commandTelemetry;
    private readonly FormVoiceCommandConfirmationHandler _confirmationHandler;
    private readonly FormVoiceCommandAdditionalFieldProposalHandler _additionalFieldProposalHandler;
    private readonly FormVoiceCommandFieldApplyFailureFlow _failureFlow;

    // Ohne konfigurierten Diagnoseempfänger wird NullDialogDecisionSink
    // verwendet. Die Entscheidungspunkte benötigen dadurch keine Nullprüfung.
    private readonly IDialogDecisionSink _decisionSink;

    public FormVoiceCommandFieldApplyService(
        IEvaluationFormTelemetry formTelemetry,
        IEvaluationCommandTelemetry commandTelemetry,
        FormVoiceCommandConfirmationHandler confirmationHandler,
        FormVoiceCommandAdditionalFieldProposalHandler additionalFieldProposalHandler,
        FormVoiceCommandFieldApplyFailureFlow failureFlow,
        IDialogDecisionSink? decisionSink = null)
    {
        _formTelemetry = formTelemetry ?? throw new ArgumentNullException(nameof(formTelemetry));
        _commandTelemetry = commandTelemetry ?? throw new ArgumentNullException(nameof(commandTelemetry));
        _confirmationHandler = confirmationHandler ?? throw new ArgumentNullException(nameof(confirmationHandler));
        _additionalFieldProposalHandler = additionalFieldProposalHandler ?? throw new ArgumentNullException(nameof(additionalFieldProposalHandler));
        _failureFlow = failureFlow ?? throw new ArgumentNullException(nameof(failureFlow));
        _decisionSink = decisionSink ?? NullDialogDecisionSink.Instance;
    }

    public async Task<FormVoiceCommandFieldHandlingResult> ApplyAsync(
        FormVoiceCommandFieldTurnContext turnContext,
        FormVoiceCommandFieldApplyRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(turnContext);
        ArgumentNullException.ThrowIfNull(request);

        var context = turnContext.Context;
        var interpreter = turnContext.Interpreter;
        var field = turnContext.Field;
        var session = turnContext.Session;
        var stateTracker = turnContext.StateTracker;
        var autoHelp = turnContext.AutoHelp;

        // Nur für dafür freigegebenes Freitextdiktat mit vorgesehener Wertwiedergabe
        // die untere Vertrauensgrenze lockern. Buchstabieren, Code- und andere
        // eingeschränkte Typen sowie maskierte Werte behalten die strengere Prüfung.
        var relaxBelowConfirmFloor = FreeTextConfidenceRelaxationPolicy.AllowsAcceptWithReadback(
            request.ExpectedInputMode,
            field.CodeStyle,
            field.ValueTypeKind,
            field.SpeakValueInConfirmation);
        var confidence = SttConfidenceGate.Assess(context, request.SttConfidencePercent, relaxBelowConfirmFloor);
        var confidenceLevel = confidence.Level;
        await _decisionSink
            .RecordAsync(
                DialogDecisions.Confidence(
                    request.SttConfidencePercent,
                    confidence.AppliedConfirmThresholdPercent,
                    confidenceLevel.ToString()),
                cancellationToken)
            .ConfigureAwait(false);

        if (confidenceLevel == SttConfidenceLevel.Insufficient)
        {
            _formTelemetry.TrackFieldAttempt(
                session,
                field.FieldId,
                request.ExpectedInputMode.ToWireValue(),
                success: false,
                sttConfidencePercent: request.SttConfidencePercent);

            return await _failureFlow
                .HandleLowConfidenceAsync(turnContext, request, cancellationToken)
                .ConfigureAwait(false);
        }

        // Bereits zusammengesetzte Werte ohne erneute Buchstaben- oder
        // Zifferninterpretation anwenden. Die weitere Normalisierung und
        // Validierung bleiben möglich.
        var inputResult = request.IsComposedValue
            ? await interpreter.TryApplyComposedValueAsync(request.TranscriptForApply).ConfigureAwait(false)
            : await interpreter.TryApplyTranscriptAsync(request.TranscriptForApply).ConfigureAwait(false);
        if (request.IsComposedValue)
        {
            await _decisionSink
                .RecordAsync(
                    DialogDecisions.ValueType(
                        field.ValueTypeKind,
                        request.TranscriptForApply.Length,
                        inputResult.ValueCaptured,
                        inputResult.NotCapturedReason.ToString()),
                    cancellationToken)
                .ConfigureAwait(false);
        }

        _formTelemetry.TrackFieldAttempt(
            session,
            field.FieldId,
            request.ExpectedInputMode.ToWireValue(),
            success: inputResult.ValueCaptured,
            sttConfidencePercent: request.SttConfidencePercent);

        if (request.AmbiguityTelemetry is not null)
        {
            var resolvedAmbiguity = request.AmbiguityTelemetry.Value;
            _commandTelemetry.TrackAmbiguityResolved(
                session,
                resolvedAmbiguity.AmbiguityType,
                resolvedAmbiguity.ResolutionStrategy,
                resolvedAmbiguity.CommandSignalClass,
                resolvedAmbiguity.Result,
                field.FieldId,
                resolvedAmbiguity.CommandId);
        }

        if (!inputResult.ValueCaptured)
        {
            return await _failureFlow
                .HandleUnrecognizedInputAsync(turnContext, request.TranscriptForApply, inputResult.ParseFailure, cancellationToken)
                .ConfigureAwait(false);
        }

        autoHelp.Reset();
        turnContext.Escalation.Reset();
        stateTracker.BeginValidation();

        if (inputResult.Violations.Length > 0)
        {
            return await _failureFlow
                .HandleValidationViolationsAsync(turnContext, request.TranscriptForApply, inputResult.Violations, cancellationToken)
                .ConfigureAwait(false);
        }

        // Nach erfolgreicher Übernahme ohne Validierungsverstoß zusätzlich erkannte
        // Feldwerte einzeln zur ausdrücklichen Zustimmung anbieten. Ohne weitere
        // Kandidaten endet dieser Schritt ohne Angebot.
        await _additionalFieldProposalHandler.ProposeAsync(
                turnContext,
                request.TranscriptForApply,
                cancellationToken)
            .ConfigureAwait(false);

        return await _confirmationHandler.HandleAsync(
                turnContext,
                new FormVoiceCommandConfirmationRequest(
                    request.TranscriptForApply,
                    request.FinalizedByExplicitAccept,
                    fromSpellingOrDigits: request.ExpectedInputMode is InputMode.Spelling or InputMode.Digits),
                cancellationToken)
            .ConfigureAwait(false);
    }
}
