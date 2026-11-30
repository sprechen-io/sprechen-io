using Sprechen.Mda.Contracts.V1.Identifiers;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal sealed class TestFormState
{
    public IFormActionVisibilityState Visibility { get; } = new FormActionTestVisibilityState();

    public IFormActionFieldAccessState FieldAccess { get; } = new FormActionTestFieldAccessState();

    public FormActionTestVariableState Variables { get; } = new();

    public RecordingFormActionNavigationState Navigation { get; } = new();
}

internal sealed class FormActionTestVisibilityState : IFormActionVisibilityState
{
    private readonly Dictionary<string, bool> _fieldVisible = new(StringComparer.Ordinal);
    private readonly Dictionary<string, bool> _fieldGroupVisible = new(StringComparer.Ordinal);

    public bool IsFieldVisible(FieldId fieldId) => _fieldVisible.GetValueOrDefault(fieldId, true);

    public bool SetFieldVisible(FieldId fieldId, bool visible)
    {
        var previous = _fieldVisible.GetValueOrDefault(fieldId, true);
        _fieldVisible[fieldId] = visible;
        return previous != visible;
    }

    public bool IsFieldGroupVisible(FieldGroupId fieldGroupId) => _fieldGroupVisible.GetValueOrDefault(fieldGroupId, true);

    public bool SetFieldGroupVisible(FieldGroupId fieldGroupId, bool visible)
    {
        var previous = _fieldGroupVisible.GetValueOrDefault(fieldGroupId, true);
        _fieldGroupVisible[fieldGroupId] = visible;
        return previous != visible;
    }
}

internal sealed class FormActionTestFieldAccessState : IFormActionFieldAccessState
{
    private readonly Dictionary<string, bool> _fieldEnabled = new(StringComparer.Ordinal);
    private readonly Dictionary<string, bool> _fieldReadOnly = new(StringComparer.Ordinal);

    public bool IsFieldEnabled(FieldId fieldId) => _fieldEnabled.GetValueOrDefault(fieldId, true);

    public bool SetFieldEnabled(FieldId fieldId, bool enabled)
    {
        var previous = _fieldEnabled.GetValueOrDefault(fieldId, true);
        _fieldEnabled[fieldId] = enabled;
        return previous != enabled;
    }

    public bool IsFieldReadOnly(FieldId fieldId) => _fieldReadOnly.GetValueOrDefault(fieldId, false);

    public bool SetFieldReadOnly(FieldId fieldId, bool readOnly)
    {
        var previous = _fieldReadOnly.GetValueOrDefault(fieldId, false);
        _fieldReadOnly[fieldId] = readOnly;
        return previous != readOnly;
    }
}

internal sealed class FormActionTestVariableState : IFormActionVariableValueState, IFormRuleRollback
{
    private readonly Dictionary<string, string> _variableValues = new(StringComparer.Ordinal);

    public string? GetVariableValue(string variableId) => _variableValues.GetValueOrDefault(variableId);

    public IReadOnlyDictionary<string, string> GetVariableValuesSnapshot()
        => new Dictionary<string, string>(_variableValues, StringComparer.Ordinal);

    FormDialogStateSnapshot IFormRuleRollback.TakeSnapshot()
        => new(
            new Dictionary<string, string>(_variableValues, StringComparer.Ordinal),
            new Dictionary<FieldGroupId, bool>(),
            new Dictionary<FieldId, bool>(),
            new Dictionary<FieldId, bool>(),
            new Dictionary<FieldId, bool>(),
            new Dictionary<FieldId, string>(),
            FocusedFieldId: null);

    void IFormRuleRollback.RestoreSnapshot(FormDialogStateSnapshot snapshot)
        => ReplaceVariableValues(snapshot.ValuesByVariableId);

    private void ReplaceVariableValues(IReadOnlyDictionary<string, string> valuesByVariableId)
    {
        ArgumentNullException.ThrowIfNull(valuesByVariableId);

        _variableValues.Clear();
        foreach (var pair in valuesByVariableId)
        {
            _variableValues[pair.Key] = pair.Value;
        }
    }

    string? IFormActionVariableValueState.GetVariableValue(VariableId variableId) => GetVariableValue(variableId);

    public bool SetVariableValue(VariableId variableId, string value)
    {
        var previousExists = _variableValues.TryGetValue(variableId, out var previous);
        _variableValues[variableId] = value;
        return !previousExists || !string.Equals(previous, value, StringComparison.Ordinal);
    }

    public bool ClearVariableValue(VariableId variableId) => _variableValues.Remove(variableId);
}

internal sealed class RecordingFormActionNavigationState : IFormActionNavigationState
{
    public string? LastNavigatedFieldGroupId { get; private set; }

    public string? LastFocusedFieldId { get; private set; }

    public bool TryNavigateToFieldGroup(FieldGroupId fieldGroupId)
    {
        LastNavigatedFieldGroupId = fieldGroupId;
        return true;
    }

    public bool TrySetFocus(FieldId fieldId)
    {
        LastFocusedFieldId = fieldId;
        return true;
    }
}
