using System.Text.Json;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormConstraintValidatorFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormConstraintValidatorTestCollection.Name)]
public sealed class FormConstraintValidatorCrossFieldTests
{
    [Fact]
    public void CompareVariables_WhenComparisonMatches_ReturnsTrue()
    {
        var result = CompareVariables(
            ("left", FormValue.FromInteger(10)),
            ("right", FormValue.FromInteger(5)),
            "gt",
            ValueTypeKinds.Integer);

        Assert.True(result);
    }

    [Fact]
    public void CompareVariables_WhenComparisonFails_ReturnsFalse()
    {
        var result = CompareVariables(
            ("left", FormValue.FromInteger(5)),
            ("right", FormValue.FromInteger(10)),
            "gt",
            ValueTypeKinds.Integer);

        Assert.False(result);
    }

    [Fact]
    public void CompareVariables_WhenOneValueMissing_ReturnsTrue()
    {
        var result = CompareVariables(
            ("left", FormValue.FromInteger(5)),
            ("right", null),
            "gt",
            ValueTypeKinds.Integer);

        Assert.True(result);
    }

    // Datumswerte werden als ISO-Zeichenketten yyyy-MM-dd übergeben.
    // Die feldübergreifende Prüfung vergleicht ihre zeitliche Reihenfolge.

    [Theory]
    [InlineData("2026-04-10", "2026-04-01", "gt", true)]   // Ende nach Beginn.
    [InlineData("2026-04-01", "2026-04-10", "gt", false)]  // Ende vor Beginn verletzt die Regel.
    [InlineData("2026-04-10", "2026-04-01", "gte", true)]
    [InlineData("2026-04-01", "2026-04-01", "gte", true)]
    [InlineData("2026-04-01", "2026-04-10", "lt", true)]
    [InlineData("2026-04-01", "2026-04-01", "eq", true)]
    [InlineData("2026-04-01", "2026-04-02", "eq", false)]
    [InlineData("2026-04-01", "2026-04-02", "neq", true)]
    public void CompareVariables_WhenBothOperandsAreDates_ComparesByOrdinal(
        string leftDate,
        string rightDate,
        string operatorValue,
        bool expected)
    {
        var result = CompareVariables(
            ("endDate", FormValue.FromString(leftDate)),
            ("startDate", FormValue.FromString(rightDate)),
            operatorValue,
            ValueTypeKinds.Date);

        Assert.Equal(expected, result);
    }

    [Fact]
    public void CompareVariables_WhenOneDateOperandMissing_ReturnsTrue()
    {
        var result = CompareVariables(
            ("endDate", FormValue.FromString("2026-04-10")),
            ("startDate", null),
            "gt",
            ValueTypeKinds.Date);

        Assert.True(result);
    }

    [Theory]
    [InlineData("2026-04-10", "not-a-date")]   // Datum und sonstiger Text sind hier nicht vergleichbar.
    [InlineData("hello", "world")]             // Zwei gewöhnliche Texte sind hier nicht vergleichbar.
    public void CompareVariables_WhenOperandsAreNotComparable_ReturnsFalse(
        string leftValue,
        string rightValue)
    {
        var result = CompareVariables(
            ("left", FormValue.FromString(leftValue)),
            ("right", FormValue.FromString(rightValue)),
            "gt",
            ValueTypeKinds.String);

        Assert.False(result);
    }

    [Fact]
    public void CompareVariables_WhenOperandsMixIntegerAndDate_ReturnsFalse()
    {
        var result = CompareVariables(
            ("left", FormValue.FromInteger(20260410)),
            ("right", FormValue.FromString("2026-04-01")),
            "gt",
            ValueTypeKinds.Integer);

        Assert.False(result);
    }

    [Fact]
    public void AllOrNone_WhenNoValuesAreSet_ReturnsTrue()
    {
        var validator = CreateValidator();

        var result = EvaluateAllOrNone(validator);

        Assert.True(result);
    }

    [Fact]
    public void AllOrNone_WhenAllValuesAreSet_ReturnsTrue()
    {
        var validator = CreateValidatorWithResolvedValues(
            ("a", FormValue.FromString("one")),
            ("b", FormValue.FromString("two")),
            ("c", FormValue.FromString("three")));

        var result = EvaluateAllOrNone(validator);

        Assert.True(result);
    }

    [Fact]
    public void AllOrNone_WhenOnlySomeValuesAreSet_ReturnsFalse()
    {
        var validator = CreateValidatorWithResolvedValues(
            ("a", FormValue.FromString("one")),
            ("b", FormValue.FromString("two")));

        var result = EvaluateAllOrNone(validator);

        Assert.False(result);
    }

    private static bool CompareVariables(
        (string VariableId, FormValue Value) left,
        (string VariableId, FormValue? Value) right,
        string operatorValue,
        string valueTypeKind)
    {
        var validator = right.Value is { } rightValue
            ? CreateValidatorWithResolvedValues(left, (right.VariableId, rightValue))
            : CreateValidatorWithResolvedValues(left);
        var constraint = CreateConstraint(
            ConstraintKinds.CompareVariables,
            CreateCompareVariablesProperties(left.VariableId, right.VariableId, operatorValue));

        return validator.IsConstraintSatisfied(
            constraint, left.VariableId, DefaultFormValue, isValueSet: false, valueTypeKind: valueTypeKind);
    }

    private static bool EvaluateAllOrNone(FormConstraintValidator validator)
    {
        var constraint = CreateAllOrNoneConstraint("a", "b", "c");
        return validator.IsConstraintSatisfied(
            constraint, "a", DefaultFormValue, isValueSet: false, valueTypeKind: ValueTypeKinds.String);
    }

    private static FormConstraintValidator CreateValidatorWithResolvedValues(
        params (string variableId, FormValue value)[] resolvedValues)
    {
        var rawValuesByVariableId = new Dictionary<string, string>(StringComparer.Ordinal);

        var resolvedValuesByVariableId = new Dictionary<string, FormValue>(StringComparer.Ordinal);
        foreach (var (variableId, value) in resolvedValues)
        {
            resolvedValuesByVariableId[variableId] = value;
        }

        return new FormConstraintValidator(
            rawValuesByVariableId,
            variableId => resolvedValuesByVariableId.TryGetValue(variableId, out var value) ? value : null);
    }

    private static ConstraintDefinition CreateAllOrNoneConstraint(params string[] variableIds)
    {
        var json = $"[{string.Join(",", variableIds.Select(variableId => $"\"{variableId}\""))}]";
        var props = new Dictionary<string, JsonElement>
        {
            [ConstraintPropertyNames.VariableIds] = ParseJsonElement(json)
        };
        return CreateConstraint(ConstraintKinds.AllOrNone, props);
    }
}
