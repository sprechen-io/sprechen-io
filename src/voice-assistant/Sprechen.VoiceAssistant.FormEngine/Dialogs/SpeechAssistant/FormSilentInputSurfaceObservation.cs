using System.Collections.Immutable;
using Sprechen.Mda.Contracts.V1.FormSurfaces;
using Sprechen.Speech.DialogRuntime.Contracts.Dialogs.SpeechAssistant;

namespace Sprechen.VoiceAssistant.FormEngine.Dialogs.SpeechAssistant;

/// <summary>
/// Projiziert die nach einer stillen Eingabe beobachteten Feldwerte, den Fokus und den Status
/// in die Oberflächenansicht des Ergebnisses.
/// </summary>
internal static class FormSilentInputSurfaceObservation
{
    internal static async Task<FormSurfaceSnapshot> ObserveAsync(
        FormDialogDefinitionState definitionState,
        IFormDialogSurfaceState surfaceState,
        FormSilentInputRequest request)
    {
        var fieldValuesById = await surfaceState.GetSurfaceFieldValuesAsync().ConfigureAwait(false);
        var focusedFieldId = await surfaceState.GetFocusedFieldIdAsync().ConfigureAwait(false);
        var detailedStatus = await surfaceState.GetDetailedStatusSnapshotAsync().ConfigureAwait(false);
        var formDisplayName = definitionState.LocalizationResolver.ResolveText(
            definitionState.Contract.DisplayName,
            definitionState.Contract.FormId.Value);

        var fieldStatusesById = detailedStatus.Fields.ToImmutableDictionary(
            field => field.FieldId,
            field => new FormSurfaceFieldStatus(
                field.FieldId,
                field.FieldGroupId,
                field.Relevant,
                field.Required,
                field.Completed,
                field.BlockingErrorCodes),
            StringComparer.Ordinal);

        var fieldGroupStatusesById = detailedStatus.FieldGroups.ToImmutableDictionary(
            fieldGroup => fieldGroup.FieldGroupId,
            fieldGroup => new FormSurfaceFieldGroupStatus(
                fieldGroup.FieldGroupId,
                fieldGroup.Relevant,
                fieldGroup.Completed,
                fieldGroup.OpenGroupErrorCodes),
            StringComparer.Ordinal);

        return new FormSurfaceSnapshot(
            FormSurfaceStage.Active,
            request.LanguageCode,
            request.ApplicationId,
            applicationDisplayName: string.Empty,
            request.FormId,
            formDisplayName,
            new FormSurfaceDefinition(),
            fieldValuesById,
            focusedFieldId,
            fieldStatusesById,
            fieldGroupStatusesById);
    }
}
