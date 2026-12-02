using System.Collections.Immutable;
using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.Speech.DialogRuntime.Contracts.Dialogs.SpeechAssistant;

/// <summary>Erzeugt Ergebnisse für Änderungen der Dialogeinstellungen.</summary>
public static class VoiceCommandPreferenceResults
{
    public static VoiceCommandDialogResult ChangeLanguage(
        string applicationId,
        string? fromFormId,
        string targetIsoCode,
        ImmutableDictionary<string, string> valuesByVariableId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(applicationId);
        ArgumentException.ThrowIfNullOrWhiteSpace(targetIsoCode);
        ArgumentNullException.ThrowIfNull(valuesByVariableId);

        var normalizedIsoCode = IsoCode.TryNormalizeIso6391(targetIsoCode)
            ?? throw new ArgumentException("Expected ISO 639-1 language code.", nameof(targetIsoCode));

        return new VoiceCommandDialogResult
        {
            Outcome = EvaluationOutcome.Aborted,
            AbortReason = EvaluationAbortReason.Abandoned,
            ApplicationId = applicationId.Trim(),
            FormId = string.IsNullOrWhiteSpace(fromFormId) ? null : fromFormId.Trim(),
            Navigation = VoiceCommandNavigationKind.ChangeLanguage,
            NavigationLanguageIsoCode = normalizedIsoCode,
            ValuesByVariableId = valuesByVariableId
        };
    }

    public static VoiceCommandDialogResult ChangePoliteness(
        string applicationId,
        string? fromFormId,
        PolitenessLevel targetPolitenessLevel,
        ImmutableDictionary<string, string> valuesByVariableId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(applicationId);
        ArgumentNullException.ThrowIfNull(valuesByVariableId);

        return new VoiceCommandDialogResult
        {
            Outcome = EvaluationOutcome.Aborted,
            AbortReason = EvaluationAbortReason.Abandoned,
            ApplicationId = applicationId.Trim(),
            FormId = string.IsNullOrWhiteSpace(fromFormId) ? null : fromFormId.Trim(),
            Navigation = VoiceCommandNavigationKind.ChangePoliteness,
            NavigationPolitenessLevel = targetPolitenessLevel,
            ValuesByVariableId = valuesByVariableId
        };
    }
}
