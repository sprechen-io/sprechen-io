using System.Text.Json;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Identifiers;
using Sprechen.VoiceAssistant.FormEngine.Dialogs.SpeechAssistant;
using Sprechen.VoiceAssistant.InputParsing.Dialogs.SpeechAssistant;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class FormContractRuleTableScenario
{
    private const string ValueVariableId = "value";

    internal static JsonDocument LoadTable()
        => ReferenceTableResources.Read("contract-rule-evaluation.reference.json");

    internal static VariableDefinition VariableWithValueType(JsonElement valueType)
        => new()
        {
            VariableId = VariableId.From(ValueVariableId),
            ValueType = valueType.Clone()
        };

    internal static string Pattern(JsonElement authoredCase)
        => authoredCase.GetProperty("pattern").GetString()!;

    internal static IEnumerable<ConstraintDefinition> LengthConstraints(JsonElement authoredCase)
    {
        if (authoredCase.TryGetProperty("minLength", out var minLength))
        {
            yield return LengthConstraint(ConstraintKinds.MinLength, ConstraintPropertyNames.MinLength, minLength.GetInt32());
        }

        if (authoredCase.TryGetProperty("maxLength", out var maxLength))
        {
            yield return LengthConstraint(ConstraintKinds.MaxLength, ConstraintPropertyNames.MaxLength, maxLength.GetInt32());
        }
    }

    internal static ConstraintDefinition BlankFieldConstraint(JsonElement authoredCase)
    {
        var ruleKind = authoredCase.GetProperty("ruleKind").GetString();
        return ruleKind switch
        {
            ConstraintKinds.Required => BuildConstraint(ConstraintKinds.Required, []),
            ConstraintKinds.Pattern => PatternConstraint(Pattern(authoredCase)),
            ConstraintKinds.MinLength => LengthConstraint(ConstraintKinds.MinLength, ConstraintPropertyNames.MinLength, authoredCase.GetProperty("minLength").GetInt32()),
            ConstraintKinds.MaxLength => LengthConstraint(ConstraintKinds.MaxLength, ConstraintPropertyNames.MaxLength, authoredCase.GetProperty("maxLength").GetInt32()),
            ConstraintKinds.OneOf => ChoiceConstraint(authoredCase),
            ConstraintKinds.Range => BoundedConstraint(authoredCase),
            _ => throw new InvalidOperationException($"The table authored a rule kind this test does not build: '{ruleKind}'.")
        };
    }

    // Die Zuordnung erhält die jeweiligen Grenznamen für ein- und zweiseitige Zahlen- und Datumsregeln.
    private static readonly Dictionary<string, string[]> BoundNamesByRuleKind = new(StringComparer.Ordinal)
    {
        [ConstraintKinds.Min] = [ConstraintPropertyNames.Min],
        [ConstraintKinds.Max] = [ConstraintPropertyNames.Max],
        [ConstraintKinds.Range] = [ConstraintPropertyNames.Min, ConstraintPropertyNames.Max],
        [ConstraintKinds.DateMin] = [ConstraintPropertyNames.MinDate],
        [ConstraintKinds.DateMax] = [ConstraintPropertyNames.MaxDate],
        [ConstraintKinds.DateRange] = [ConstraintPropertyNames.MinDate, ConstraintPropertyNames.MaxDate]
    };

    internal static ConstraintDefinition BoundedConstraint(JsonElement authoredCase)
    {
        var ruleKind = authoredCase.GetProperty("ruleKind").GetString()!;
        if (!BoundNamesByRuleKind.TryGetValue(ruleKind, out var boundNames))
        {
            throw new InvalidOperationException($"The table authored a rule kind this test does not build: '{ruleKind}'.");
        }

        return BuildConstraint(
            ruleKind,
            [.. boundNames
                .Where(propertyName => authoredCase.TryGetProperty(propertyName, out _))
                .Select(propertyName => (Name: propertyName, Value: authoredCase.GetProperty(propertyName).Clone()))]);
    }

    internal static ConstraintDefinition PatternConstraint(string pattern)
        => BuildConstraint(ConstraintKinds.Pattern, [(ConstraintPropertyNames.Pattern, JsonSerializer.SerializeToElement(pattern))]);

    private static ConstraintDefinition LengthConstraint(string kind, string propertyName, int bound)
        => BuildConstraint(kind, [(propertyName, JsonSerializer.SerializeToElement(bound))]);

    internal static ConstraintDefinition ChoiceConstraint(JsonElement authoredCase)
        => BuildConstraint(ConstraintKinds.OneOf, [(ConstraintPropertyNames.Values, authoredCase.GetProperty("values").Clone())]);

    private static ConstraintDefinition BuildConstraint(string kind, (string Name, JsonElement Value)[] properties)
        => new()
        {
            ConstraintId = $"constraint.{kind}",
            Kind = ConstraintKindExtensions.TryFromWireToken(kind, out var parsedKind)
                ? parsedKind
                : throw new InvalidOperationException($"The test built a constraint kind the contract vocabulary does not know: '{kind}'."),
            Target = new ConstraintTargetRef { Kind = TargetKinds.Variable, VariableId = VariableId.From(ValueVariableId) },
            Severity = ConstraintSeverity.Error,
            Message = new LocalizedText { ["de"] = "Fehler" },
            AdditionalProperties = properties.ToDictionary(property => property.Name, property => property.Value, StringComparer.Ordinal)
        };

    internal static bool IsBroken(JsonElement authoredCase, ConstraintDefinition constraint, bool isValueSet = true)
    {
        var value = authoredCase.GetProperty("value").GetString()!;
        var valueTypeKind = authoredCase.TryGetProperty("valueTypeKind", out var authoredKind)
            ? authoredKind.GetString()!
            : ValueTypeKinds.String;

        // Der Validator erhält den Rohtext und den nach Feldtyp aufgelösten Wert.
        // Scheitert die Umwandlung, bleibt der aufgelöste Wert beim Standardwert.
        var parsedValue = FormValueParsers.TryParseFormValue(value, valueTypeKind, out var parsed) ? parsed : default;
        var validator = new FormConstraintValidator(
            new Dictionary<string, string>(StringComparer.Ordinal) { [ValueVariableId] = value },
            variableId => variableId == ValueVariableId ? parsedValue : null);

        return !validator.IsConstraintSatisfied(
            constraint,
            ValueVariableId,
            parsedValue,
            isValueSet,
            valueTypeKind);
    }

    // Erkennt Regelarten mit genau einer Grenze.
    internal static bool StatesItsBoundAlone(JsonElement authoredCase)
        => BoundNamesByRuleKind.TryGetValue(authoredCase.GetProperty("ruleKind").GetString()!, out var boundNames)
            && boundNames.Length == 1;
}
