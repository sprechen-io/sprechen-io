using System.Collections.Immutable;

namespace Sprechen.Speech.DialogRuntime.Contracts.Dialogs.SpeechAssistant;

/// <summary>Erzeugt Ergebnisse für die Navigation zwischen Anwendungen und Formularen.</summary>
public static class VoiceCommandNavigationResults
{
    public static VoiceCommandDialogResult BackToFormSelection(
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
            Navigation = VoiceCommandNavigationKind.BackToFormSelection,
            ValuesByVariableId = valuesByVariableId
        };
    }

    public static VoiceCommandDialogResult BackToAppSelection(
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
            Navigation = VoiceCommandNavigationKind.BackToAppSelection,
            ValuesByVariableId = valuesByVariableId
        };
    }

    public static VoiceCommandDialogResult SwitchForm(
        string applicationId,
        string? fromFormId,
        string toFormId,
        ImmutableDictionary<string, string> valuesByVariableId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(applicationId);
        ArgumentException.ThrowIfNullOrWhiteSpace(toFormId);
        ArgumentNullException.ThrowIfNull(valuesByVariableId);

        return new VoiceCommandDialogResult
        {
            Outcome = EvaluationOutcome.Aborted,
            AbortReason = EvaluationAbortReason.Abandoned,
            ApplicationId = applicationId.Trim(),
            FormId = string.IsNullOrWhiteSpace(fromFormId) ? null : fromFormId.Trim(),
            Navigation = VoiceCommandNavigationKind.SwitchForm,
            NavigationFormId = toFormId.Trim(),
            ValuesByVariableId = valuesByVariableId
        };
    }
}
