using System.Text.Json;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Identifiers;

namespace Sprechen.VoiceAssistant.Dialogs.Tests;

internal sealed class GermanStringFieldFactory
{
    private readonly JsonElement _stringValueType = JsonDocument.Parse("{\"kind\":\"string\"}").RootElement;

    internal (VariableDefinition Variable, FieldDefinition Field) Create(FieldId fieldId, VariableId variableId, string label)
        => (
            new VariableDefinition
            {
                VariableId = variableId,
                Name = variableId.Value,
                ValueType = _stringValueType
            },
            new FieldDefinition
            {
                FieldId = fieldId,
                VariableId = variableId,
                Label = new LocalizedText { ["de"] = label },
                Editability = FieldEditability.UserEditable
            });
}
