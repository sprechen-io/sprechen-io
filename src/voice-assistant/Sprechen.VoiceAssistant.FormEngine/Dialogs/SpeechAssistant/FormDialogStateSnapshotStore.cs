using Sprechen.Mda.Contracts.V1.Identifiers;

namespace Sprechen.VoiceAssistant.FormEngine.Dialogs.SpeechAssistant;

/// <summary>
/// Erfasst den veränderlichen Formularzustand samt Fokus und prüft nach einer
/// Wiederherstellung, ob das Fokusziel noch verfügbar ist.
/// </summary>
internal sealed class FormDialogStateSnapshotStore : IFormRuleRollback
{
    private readonly FormMutableStateStore _state;
    private readonly FormNavigator _navigator;

    internal FormDialogStateSnapshotStore(FormMutableStateStore state, FormNavigator navigator)
    {
        _state = state ?? throw new ArgumentNullException(nameof(state));
        _navigator = navigator ?? throw new ArgumentNullException(nameof(navigator));
    }

    FormDialogStateSnapshot IFormRuleRollback.TakeSnapshot()
        => Take(
            _state.ValuesByVariableId,
            _state.FieldGroupVisibleById,
            _state.FieldVisibleById,
            _state.FieldEnabledById,
            _state.FieldReadOnlyById,
            _state.FieldInputModeOverrides,
            _state.FocusedFieldId?.Value);

    void IFormRuleRollback.RestoreSnapshot(FormDialogStateSnapshot snapshot)
    {
        _state.RestoreSnapshot(snapshot);
        _navigator.EnsureFocusIsValid();
    }

    public static FormDialogStateSnapshot Take(
        IReadOnlyDictionary<string, string> valuesByVariableId,
        IReadOnlyDictionary<FieldGroupId, bool> fieldGroupVisibleById,
        IReadOnlyDictionary<FieldId, bool> fieldVisibleById,
        IReadOnlyDictionary<FieldId, bool> fieldEnabledById,
        IReadOnlyDictionary<FieldId, bool> fieldReadOnlyById,
        IReadOnlyDictionary<FieldId, string> fieldInputModeOverrides,
        string? focusedFieldId)
    {
        ArgumentNullException.ThrowIfNull(valuesByVariableId);
        ArgumentNullException.ThrowIfNull(fieldGroupVisibleById);
        ArgumentNullException.ThrowIfNull(fieldVisibleById);
        ArgumentNullException.ThrowIfNull(fieldEnabledById);
        ArgumentNullException.ThrowIfNull(fieldReadOnlyById);
        ArgumentNullException.ThrowIfNull(fieldInputModeOverrides);

        return new FormDialogStateSnapshot(
            ValuesByVariableId: valuesByVariableId.ToDictionary(StringComparer.Ordinal),
            FieldGroupVisibleById: fieldGroupVisibleById.ToDictionary(),
            FieldVisibleById: fieldVisibleById.ToDictionary(),
            FieldEnabledById: fieldEnabledById.ToDictionary(),
            FieldReadOnlyById: fieldReadOnlyById.ToDictionary(),
            FieldInputModeOverrides: fieldInputModeOverrides.ToDictionary(),
            FocusedFieldId: focusedFieldId);
    }
}
