using System.Collections.Immutable;

namespace Sprechen.Speech.DialogRuntime.Contracts.Dialogs.SpeechAssistant;

/// <summary>Erzeugt Ergebnisse für Abschluss oder Unterbrechung eines Dialogs.</summary>
public static class VoiceCommandLifecycleResults
{
    public static VoiceCommandDialogResult Submitted(
        string applicationId,
        string formId,
        ImmutableDictionary<string, string> valuesByVariableId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(applicationId);
        ArgumentException.ThrowIfNullOrWhiteSpace(formId);
        ArgumentNullException.ThrowIfNull(valuesByVariableId);

        return new VoiceCommandDialogResult
        {
            Outcome = EvaluationOutcome.Submitted,
            ApplicationId = applicationId.Trim(),
            FormId = formId.Trim(),
            ValuesByVariableId = valuesByVariableId
        };
    }

    public static VoiceCommandDialogResult Cancelled(
        string applicationId,
        string? formId,
        ImmutableDictionary<string, string> valuesByVariableId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(applicationId);
        ArgumentNullException.ThrowIfNull(valuesByVariableId);

        return new VoiceCommandDialogResult
        {
            Outcome = EvaluationOutcome.Aborted,
            AbortReason = EvaluationAbortReason.Cancelled,
            ApplicationId = applicationId.Trim(),
            FormId = string.IsNullOrWhiteSpace(formId) ? null : formId.Trim(),
            ValuesByVariableId = valuesByVariableId
        };
    }

    public static VoiceCommandDialogResult Abandoned(
        string applicationId,
        string? formId,
        ImmutableDictionary<string, string> valuesByVariableId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(applicationId);
        ArgumentNullException.ThrowIfNull(valuesByVariableId);

        return new VoiceCommandDialogResult
        {
            Outcome = EvaluationOutcome.Aborted,
            AbortReason = EvaluationAbortReason.Abandoned,
            ApplicationId = applicationId.Trim(),
            FormId = string.IsNullOrWhiteSpace(formId) ? null : formId.Trim(),
            ValuesByVariableId = valuesByVariableId
        };
    }

    public static VoiceCommandDialogResult Paused(
        string applicationId,
        string formId,
        ImmutableDictionary<string, string> valuesByVariableId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(applicationId);
        ArgumentException.ThrowIfNullOrWhiteSpace(formId);
        ArgumentNullException.ThrowIfNull(valuesByVariableId);

        return new VoiceCommandDialogResult
        {
            Outcome = EvaluationOutcome.Aborted,
            AbortReason = EvaluationAbortReason.Abandoned,
            WasPaused = true,
            ApplicationId = applicationId.Trim(),
            FormId = formId.Trim(),
            ValuesByVariableId = valuesByVariableId
        };
    }

    public static VoiceCommandDialogResult AbandonedWithoutContext(
        ImmutableDictionary<string, string> valuesByVariableId)
    {
        ArgumentNullException.ThrowIfNull(valuesByVariableId);

        return new VoiceCommandDialogResult
        {
            Outcome = EvaluationOutcome.Aborted,
            AbortReason = EvaluationAbortReason.Abandoned,
            ValuesByVariableId = valuesByVariableId
        };
    }
}
