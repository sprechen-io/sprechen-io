using System.Text.Json;
using Sprechen.Mda.Contracts.V1;

using Sprechen.Speech.TestDoubles;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class FormContractTestValues
{
    internal static FormContract CreateGermanContract(
        string applicationId,
        string formId,
        string displayName,
        string entryGroupId)
        => new()
        {
            SchemaVersion = "1",
            ContractVersion = "1",
            ApplicationId = applicationId,
            FormId = FormId.From(formId),
            DisplayName = new LocalizedText { ["de"] = displayName },
            SupportedLanguages = ["de"],
            EntryFieldGroupId = FieldGroupId.From(entryGroupId),
            StrictLocalization = true
        };

    internal static FormContract CreateGermanSingleFieldContract(
        string applicationId,
        string formId,
        string displayName,
        FieldDefinition field)
    {
        var contract = CreateGermanContract(applicationId, formId, displayName, "main");
        contract.Fields = [field];
        contract.FieldGroups = [GermanFormTestBuilder.CreateGroup("main", "Main", field.FieldId.Value)];
        return contract;
    }

    internal static VariableDefinition CreateStringVariable(string variableId, string? formatHint = null)
    {
        return new VariableDefinition
        {
            VariableId = VariableId.From(variableId),
            Name = variableId,
            ValueType = formatHint is null
                ? CreateValueType("string")
                : CreateStringValueTypeWithFormatHint(formatHint)
        };
    }

    internal static JsonElement CreateValueType(string kind)
    {
        using var doc = JsonDocument.Parse($"{{\"kind\":\"{kind}\"}}");
        return doc.RootElement.Clone();
    }

    internal static ConstraintDefinition CreateGermanFieldErrorConstraint(
        string constraintId,
        FieldId fieldId,
        ConstraintKind kind,
        string code,
        string message,
        params (string Name, JsonElement Value)[] properties)
        => CreateGermanFieldErrorConstraint(
            constraintId, fieldId, kind, code, message,
            properties.ToDictionary(property => property.Name, property => property.Value));

    internal static ConstraintDefinition CreateGermanFieldErrorConstraint(
        string constraintId,
        FieldId fieldId,
        ConstraintKind kind,
        string code,
        string message,
        Dictionary<string, JsonElement> additionalProperties)
        => new()
        {
            ConstraintId = constraintId,
            Target = new ConstraintTargetRef { Kind = TargetKinds.Field, FieldId = fieldId },
            Severity = ConstraintSeverity.Error,
            Code = code,
            Message = new LocalizedText { ["de"] = message },
            Kind = kind,
            AdditionalProperties = additionalProperties
        };

    private static JsonElement CreateStringValueTypeWithFormatHint(string formatHint)
    {
        using var doc = JsonDocument.Parse($$"""{"kind":"string","formatHint":"{{formatHint}}"}""");
        return doc.RootElement.Clone();
    }
}
