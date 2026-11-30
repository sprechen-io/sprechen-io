using System.Text.Json;
using Sprechen.Contracts.FormSurfaces;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.FormSurfaces;
using Sprechen.Mda.Contracts.V1.Identifiers;
using Sprechen.Tests.TestDoubles;

namespace Sprechen.Forms.Tests.Services;

internal static class ReferenceFormFieldBuilderTestData
{
    internal static FormContract CreateContract() => ContactProfileTestData.CreateContract("sample.profile");

    internal static VariableDefinition CreateVariable(
        string variableId,
        string name,
        string valueTypeJson,
        string? semanticTag = null)
    {
        return new VariableDefinition
        {
            VariableId = VariableId.From(variableId),
            Name = name,
            ValueType = ParseJsonElement(valueTypeJson),
            SemanticTag = semanticTag
        };
    }

    internal static FieldDefinition CreateEditableField(string fieldId, string variableId, string label)
    {
        return new FieldDefinition
        {
            FieldId = FieldId.From(fieldId),
            VariableId = VariableId.From(variableId),
            Label = new LocalizedText { ["de"] = label },
            Editability = FieldEditability.UserEditable
        };
    }

    internal static FieldGroupMember CreateFieldMember(string fieldId)
    {
        return new FieldGroupMember { Kind = "field", FieldId = FieldId.From(fieldId) };
    }

    internal static FormContract CreateContractWithEmailValueType(string valueTypeJson, string? semanticTag)
    {
        var contract = CreateContract();
        contract.Variables[0].ValueType = ParseJsonElement(valueTypeJson);
        contract.Variables[0].SemanticTag = semanticTag;
        return contract;
    }

    internal static FormContract CreateContractWithConstraint(string kind, string propertyName, string propertyJson)
    {
        return CreateContractWithConstraint(kind, new Dictionary<string, JsonElement>
        {
            [propertyName] = ParseJsonElement(propertyJson)
        });
    }

    internal static FormContract CreateContractWithConstraint(string kind, Dictionary<string, JsonElement>? additionalProperties)
    {
        var contract = CreateContract();
        contract.Constraints =
        [
            new ConstraintDefinition
            {
                ConstraintId = "test-constraint",
                Target = new ConstraintTargetRef { Kind = "field", FieldId = FieldId.From("email") },
                Severity = ConstraintSeverity.Error,
                Code = "E_TEST",
                Kind = ConstraintKindExtensions.TryFromWireToken(kind, out var parsedKind) ? parsedKind : ConstraintKind.Unknown,
                AdditionalProperties = additionalProperties
            }
        ];
        return contract;
    }

    internal static FormSurfaceDefinition ProjectForm(FormContract contract)
    {
        return new FormSurfaceDefinitionBuilder().BuildFormSurfaceDefinition(contract, "de", PolitenessLevel.Formal);
    }

    internal static List<FormSurfaceField> ProjectFields(FormContract contract)
    {
        return ProjectForm(contract).Fields;
    }

    private static JsonElement ParseJsonElement(string json)
    {
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }
}
