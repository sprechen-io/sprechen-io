using System.Globalization;
using System.Text.Json;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormConstraintValidatorFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class FormConstraintBoundaryFixture
{
    internal static ConstraintDefinition CreateConstraintWithProperties(
        string kind,
        params (string Name, JsonElement Value)[] properties)
        => CreateConstraint(kind, properties.ToDictionary(property => property.Name, property => property.Value));

    internal static bool EvaluateCount(ConstraintDefinition constraint, int count)
    {
        var validator = CreateValidator(("count", count.ToString(CultureInfo.InvariantCulture)));
        return validator.IsConstraintSatisfied(
            constraint, "count", FormValue.FromInteger(count), isValueSet: true, valueTypeKind: ValueTypeKinds.Integer);
    }

    internal static bool EvaluateText(ConstraintDefinition constraint, string variableId, string text)
        => EvaluateString(constraint, variableId, text, ValueTypeKinds.String);

    internal static bool EvaluateUnsetText(ConstraintDefinition constraint, string variableId)
        => CreateValidator().IsConstraintSatisfied(
            constraint, variableId, DefaultFormValue, isValueSet: false, valueTypeKind: ValueTypeKinds.String);

    internal static bool EvaluateString(ConstraintDefinition constraint, string variableId, string value, string valueTypeKind)
    {
        var validator = CreateValidator((variableId, value));
        return validator.IsConstraintSatisfied(
            constraint, variableId, FormValue.FromString(value), isValueSet: true, valueTypeKind: valueTypeKind);
    }
}
