using System.Text.Json;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class FormConstraintValidatorFixture
{
    // Standardwert für Fälle, in denen der aufgelöste Wert nicht relevant ist.
    internal static readonly FormValue DefaultFormValue = default;

    internal static FormConstraintValidator CreateValidator(params (string variableId, string rawValue)[] values)
    {
        var dict = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (variableId, rawValue) in values)
        {
            dict[variableId] = rawValue;
        }

        return new FormConstraintValidator(dict, _ => null);
    }

    internal static ConstraintDefinition CreateConstraint(string? kind, Dictionary<string, JsonElement>? additionalProperties = null)
    {
        return new ConstraintDefinition
        {
            ConstraintId = "test-constraint",
            Kind = ConstraintKindExtensions.TryFromWireToken(kind, out var parsedKind) ? parsedKind : ConstraintKind.Unknown,
            Target = new ConstraintTargetRef { Kind = TargetKinds.Variable, VariableId = VariableId.From("testVar") },
            Severity = ConstraintSeverity.Error,
            AdditionalProperties = additionalProperties
        };
    }

    internal static ConstraintDefinition CreateCompareVariablesConstraint(
        string leftVariableId,
        string rightVariableId,
        string operatorValue)
    {
        return new ConstraintDefinition
        {
            ConstraintId = "compare",
            Kind = ConstraintKind.CompareVariables,
            Target = new ConstraintTargetRef { Kind = TargetKinds.Variable, VariableId = VariableId.From(leftVariableId) },
            Severity = ConstraintSeverity.Error,
            AdditionalProperties = CreateCompareVariablesProperties(leftVariableId, rightVariableId, operatorValue)
        };
    }

    internal static Dictionary<string, JsonElement> CreateCompareVariablesProperties(
        string leftVariableId,
        string rightVariableId,
        string operatorValue)
    {
        return new Dictionary<string, JsonElement>
        {
            [ConstraintPropertyNames.LeftVariableId] = ParseJsonElement($"\"{leftVariableId}\""),
            [ConstraintPropertyNames.RightVariableId] = ParseJsonElement($"\"{rightVariableId}\""),
            [ConstraintPropertyNames.Operator] = ParseJsonElement($"\"{operatorValue}\"")
        };
    }

    internal static JsonElement ParseJsonElement(string json)
    {
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }
}
