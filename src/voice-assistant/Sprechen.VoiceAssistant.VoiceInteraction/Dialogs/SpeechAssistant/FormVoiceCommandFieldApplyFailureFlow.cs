using System.Collections.Immutable;
using Sprechen.Mda.Contracts.V1.Telemetry;

namespace Sprechen.VoiceAssistant.VoiceInteraction.Dialogs.SpeechAssistant;

/// <summary>
/// Wählt und veranlasst die Rückmeldung, wenn Erkennung, Wertübernahme oder
/// Validierung eines Feldwerts fehlschlägt.
/// </summary>
internal sealed class FormVoiceCommandFieldApplyFailureFlow
{
    private readonly IEvaluationFormTelemetry _formTelemetry;
    private readonly FormVoiceCommandFieldErrorHandlingService _fieldErrorHandlingService;
    private readonly FormVoiceCommandConfirmationValuePresenter _confirmationValuePresenter;
    private readonly FormVoiceCommandSpellingEscalationFlow _spellingEscalationFlow;
    private readonly FormRepairReasonResolver _repairReasonResolver;

    public FormVoiceCommandFieldApplyFailureFlow(
        IEvaluationFormTelemetry formTelemetry,
        FormVoiceCommandFieldErrorHandlingService fieldErrorHandlingService,
        FormVoiceCommandConfirmationValuePresenter confirmationValuePresenter,
        FormVoiceCommandSpellingEscalationFlow spellingEscalationFlow,
        FormRepairReasonResolver repairReasonResolver)
    {
        _formTelemetry = formTelemetry ?? throw new ArgumentNullException(nameof(formTelemetry));
        _fieldErrorHandlingService = fieldErrorHandlingService ?? throw new ArgumentNullException(nameof(fieldErrorHandlingService));
        _confirmationValuePresenter = confirmationValuePresenter ?? throw new ArgumentNullException(nameof(confirmationValuePresenter));
        _spellingEscalationFlow = spellingEscalationFlow ?? throw new ArgumentNullException(nameof(spellingEscalationFlow));
        _repairReasonResolver = repairReasonResolver ?? throw new ArgumentNullException(nameof(repairReasonResolver));
    }

    public async Task<FormVoiceCommandFieldHandlingResult> HandleLowConfidenceAsync(
        FormVoiceCommandFieldTurnContext turnContext,
        FormVoiceCommandFieldApplyRequest request,
        CancellationToken cancellationToken)
    {
        // Bei zu niedrigem Vertrauen nach Buchstabieren gezielte Korrekturen anbieten.
        var spellingEscalationResult = await _spellingEscalationFlow
            .TryEscalateAsync(turnContext, request, SttConfidenceLevel.Insufficient, cancellationToken)
            .ConfigureAwait(false);
        if (spellingEscalationResult is not null)
        {
            return spellingEscalationResult;
        }

        // Das abgelehnte Transkript soll nicht als verlässliche Wiedergabe
        // der tatsächlich gesprochenen Antwort verwendet werden.
        return await HandleRecognitionFailureAsync(
                turnContext,
                request.TranscriptForApply,
                FormVoiceCommandFieldErrorCodes.LowSttConfidence,
                FormRepairReason.ConfidenceRejected,
                cancellationToken)
            .ConfigureAwait(false);
    }

    public Task<FormVoiceCommandFieldHandlingResult> HandleUnrecognizedInputAsync(
        FormVoiceCommandFieldTurnContext turnContext,
        string transcript,
        FormTranscriptParseFailure? parseFailure,
        CancellationToken cancellationToken)
    {
        var repairReason = _repairReasonResolver.Resolve(
            parseFailure,
            confidenceRejected: false,
            transcript,
            turnContext.Context.IsoCode);

        return HandleRecognitionFailureAsync(
            turnContext,
            transcript,
            FormVoiceCommandFieldErrorCodes.UnrecognizedInput,
            repairReason,
            cancellationToken);
    }

    public async Task<FormVoiceCommandFieldHandlingResult> HandleValidationViolationsAsync(
        FormVoiceCommandFieldTurnContext turnContext,
        string transcript,
        ImmutableArray<FormConstraintViolation> violations,
        CancellationToken cancellationToken)
    {
        foreach (var violation in violations)
        {
            _formTelemetry.TrackConstraintViolation(
                turnContext.Session,
                violation.FieldId,
                violation.Code,
                violation.Severity,
                violation.Scope,
                violation.FieldGroupId,
                TelemetryErrorTriggers.UserInput);
        }

        var firstViolation = violations[0];
        var understoodValue = await _confirmationValuePresenter
            .BuildUnderstoodValueAsync(turnContext, transcript)
            .ConfigureAwait(false);

        var context = turnContext.Context;
        return await _fieldErrorHandlingService.HandleValidationViolationAsync(
                turnContext,
                firstViolation.ConstraintId,
                FormConstraintViolationPromptFormatter.FormatViolationPrompt(
                    context.Contract,
                    context.IsoCode,
                    context.VoiceSettings.GetPolitenessLevel(),
                    firstViolation,
                    new ConstraintViolationRendering(
                        turnContext.Field.Label,
                        understoodValue.Value,
                        understoodValue.IncludesValue)),
                cancellationToken)
            .ConfigureAwait(false);
    }

    private Task<FormVoiceCommandFieldHandlingResult> HandleRecognitionFailureAsync(
        FormVoiceCommandFieldTurnContext turnContext,
        string transcript,
        string issueCode,
        FormRepairReason repairReason,
        CancellationToken cancellationToken)
    {
        var field = turnContext.Field;
        return _fieldErrorHandlingService.HandlePromptedFailureAsync(
            turnContext,
            issueCode,
            turnContext.Escalation.SelectUnrecognizedInputPrompt(
                turnContext.Context,
                field,
                transcript,
                repairReason,
                offerConstructiveFallback: ShouldOfferConstructiveFallback(field),
                isPrimaryFieldValueEntry: true,
                isAutoHelpDue: turnContext.AutoHelp.IsHelpDueOnNextFailure(field.FieldId)),
            TelemetryErrorTriggers.SystemRecognition,
            cancellationToken);
    }

    private static bool ShouldOfferConstructiveFallback(FormFieldSnapshot field)
    {
        var effectiveInteractionType = FieldInteractionSemantics.ResolveEffectiveInteractionType(
            field.CodeStyle,
            field.ValueTypeKind);

        return effectiveInteractionType is not EffectiveFieldInteractionTypes.Date
            and not EffectiveFieldInteractionTypes.Time
            and not EffectiveFieldInteractionTypes.MultiSelect;
    }
}
