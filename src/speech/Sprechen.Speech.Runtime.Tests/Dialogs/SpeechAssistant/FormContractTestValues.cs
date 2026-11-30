using System.Text.Json;
using Sprechen.Mda.Contracts.V1;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class FormContractTestValues
{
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
