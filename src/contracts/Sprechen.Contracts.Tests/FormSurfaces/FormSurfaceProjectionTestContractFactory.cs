using System.Text.Json;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Identifiers;

namespace Sprechen.Contracts.Tests.FormSurfaces;

internal sealed class FormSurfaceProjectionTestContractFactory
{
    public FormContract CreateContractShell()
    {
        return new FormContract
        {
            SchemaVersion = "1",
            ContractVersion = "1",
            ApplicationId = "sample.simple",
            FormId = FormId.From("surface-demo"),
            SupportedLanguages = ["de", "en", "es"],
            DefaultLanguage = "de",
            EntryFieldGroupId = FieldGroupId.From("entry"),
            StrictLocalization = false
        };
    }

    public VariableDefinition CreateVariable(string variableId, string valueTypeJson)
    {
        return new VariableDefinition
        {
            VariableId = VariableId.From(variableId),
            Name = variableId,
            ValueType = ParseJsonElement(valueTypeJson)
        };
    }

    public FieldDefinition CreateField(string fieldId, string variableId, string label)
    {
        return new FieldDefinition
        {
            FieldId = FieldId.From(fieldId),
            VariableId = VariableId.From(variableId),
            Label = new LocalizedText { ["de"] = label },
            Editability = FieldEditability.UserEditable
        };
    }

    public ConstraintDefinition CreateConstraint(
        string constraintId,
        string fieldId,
        string kind,
        Dictionary<string, JsonElement> additionalProperties)
    {
        return new ConstraintDefinition
        {
            ConstraintId = constraintId,
            Target = new ConstraintTargetRef { Kind = TargetKinds.Field, FieldId = FieldId.From(fieldId) },
            Severity = ConstraintSeverity.Error,
            Code = constraintId,
            Message = new LocalizedText { ["de"] = constraintId },
            Kind = ConstraintKindExtensions.TryFromWireToken(kind, out var parsedKind) ? parsedKind : ConstraintKind.Unknown,
            AdditionalProperties = additionalProperties
        };
    }

    public JsonElement ParseJsonElement(string json)
    {
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }
}
