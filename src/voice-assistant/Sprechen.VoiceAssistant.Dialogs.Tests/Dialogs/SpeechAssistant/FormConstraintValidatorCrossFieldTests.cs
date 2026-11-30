using System.Text.Json;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormConstraintValidatorFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormConstraintValidatorTestCollection.Name)]
public sealed class FormConstraintValidatorCrossFieldTests
{
    [Fact]
    public void CompareVariables_WhenComparisonMatches_ReturnsTrue()
    {
        var validator = CreateValidatorWithResolvedValues(
            [],
            ("left", FormValue.FromInteger(10)),
            ("right", FormValue.FromInteger(5)));
        var constraint = CreateCompareVariablesConstraint("left", "right", "gt");

        var result = validator.IsConstraintSatisfied(constraint, "left", DefaultFormValue, isValueSet: false, valueTypeKind: ValueTypeKinds.Integer);

        Assert.True(result);
    }

    [Fact]
    public void CompareVariables_WhenComparisonFails_ReturnsFalse()
    {
        var validator = CreateValidatorWithResolvedValues(
            [],
            ("left", FormValue.FromInteger(5)),
            ("right", FormValue.FromInteger(10)));
        var constraint = CreateCompareVariablesConstraint("left", "right", "gt");

        var result = validator.IsConstraintSatisfied(constraint, "left", DefaultFormValue, isValueSet: false, valueTypeKind: ValueTypeKinds.Integer);

        Assert.False(result);
    }

    [Fact]
    public void CompareVariables_WhenOneValueMissing_ReturnsTrue()
    {
        var validator = CreateValidatorWithResolvedValues(
            [],
            ("left", FormValue.FromInteger(5)));
        var constraint = CreateCompareVariablesConstraint("left", "right", "gt");

        var result = validator.IsConstraintSatisfied(constraint, "left", DefaultFormValue, isValueSet: false, valueTypeKind: ValueTypeKinds.Integer);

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
        var validator = CreateValidatorWithResolvedValues(
            [],
            ("endDate", FormValue.FromString(leftDate)),
            ("startDate", FormValue.FromString(rightDate)));
        var constraint = CreateCompareVariablesConstraint("endDate", "startDate", operatorValue);

        var result = validator.IsConstraintSatisfied(constraint, "endDate", DefaultFormValue, isValueSet: false, valueTypeKind: ValueTypeKinds.Date);

        Assert.Equal(expected, result);
    }

    [Fact]
    public void CompareVariables_WhenOneDateOperandMissing_ReturnsTrue()
    {
        var validator = CreateValidatorWithResolvedValues(
            [],
            ("endDate", FormValue.FromString("2026-04-10")));
        var constraint = CreateCompareVariablesConstraint("endDate", "startDate", "gt");

        var result = validator.IsConstraintSatisfied(constraint, "endDate", DefaultFormValue, isValueSet: false, valueTypeKind: ValueTypeKinds.Date);

        Assert.True(result);
    }

    [Theory]
    [InlineData("2026-04-10", "not-a-date")]   // Datum und sonstiger Text sind hier nicht vergleichbar.
    [InlineData("hello", "world")]             // Zwei gewöhnliche Texte sind hier nicht vergleichbar.
    public void CompareVariables_WhenOperandsAreNotComparable_ReturnsFalse(
        string leftValue,
        string rightValue)
    {
        var validator = CreateValidatorWithResolvedValues(
            [],
            ("left", FormValue.FromString(leftValue)),
            ("right", FormValue.FromString(rightValue)));
        var constraint = CreateCompareVariablesConstraint("left", "right", "gt");

        var result = validator.IsConstraintSatisfied(constraint, "left", DefaultFormValue, isValueSet: false, valueTypeKind: ValueTypeKinds.String);

        Assert.False(result);
    }

    [Fact]
    public void CompareVariables_WhenOperandsMixIntegerAndDate_ReturnsFalse()
    {
        var validator = CreateValidatorWithResolvedValues(
            [],
            ("left", FormValue.FromInteger(20260410)),
            ("right", FormValue.FromString("2026-04-01")));
        var constraint = CreateCompareVariablesConstraint("left", "right", "gt");

        var result = validator.IsConstraintSatisfied(constraint, "left", DefaultFormValue, isValueSet: false, valueTypeKind: ValueTypeKinds.Integer);

        Assert.False(result);
    }

    [Fact]
    public void AllOrNone_WhenNoValuesAreSet_ReturnsTrue()
    {
        var validator = CreateValidator();
        var constraint = CreateAllOrNoneConstraint("a", "b", "c");

        var result = validator.IsConstraintSatisfied(constraint, "a", DefaultFormValue, isValueSet: false, valueTypeKind: ValueTypeKinds.String);

        Assert.True(result);
    }

    [Fact]
    public void AllOrNone_WhenAllValuesAreSet_ReturnsTrue()
    {
        var validator = CreateValidatorWithResolvedValues(
            [],
            ("a", FormValue.FromString("one")),
            ("b", FormValue.FromString("two")),
            ("c", FormValue.FromString("three")));
        var constraint = CreateAllOrNoneConstraint("a", "b", "c");

        var result = validator.IsConstraintSatisfied(constraint, "a", DefaultFormValue, isValueSet: false, valueTypeKind: ValueTypeKinds.String);

        Assert.True(result);
    }

    [Fact]
    public void AllOrNone_WhenOnlySomeValuesAreSet_ReturnsFalse()
    {
        var validator = CreateValidatorWithResolvedValues(
            [],
            ("a", FormValue.FromString("one")),
            ("b", FormValue.FromString("two")));
        var constraint = CreateAllOrNoneConstraint("a", "b", "c");

        var result = validator.IsConstraintSatisfied(constraint, "a", DefaultFormValue, isValueSet: false, valueTypeKind: ValueTypeKinds.String);

        Assert.False(result);
    }

    private static FormConstraintValidator CreateValidatorWithResolvedValues(
        (string variableId, string rawValue)[] rawValues,
        params (string variableId, FormValue value)[] resolvedValues)
    {
        var rawValuesByVariableId = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (variableId, rawValue) in rawValues)
        {
            rawValuesByVariableId[variableId] = rawValue;
        }

        var resolvedValuesByVariableId = new Dictionary<string, FormValue>(StringComparer.Ordinal);
        foreach (var (variableId, value) in resolvedValues)
        {
            resolvedValuesByVariableId[variableId] = value;
        }

        return new FormConstraintValidator(
            rawValuesByVariableId,
            variableId => resolvedValuesByVariableId.TryGetValue(variableId, out var value) ? value : null);
    }

    private static ConstraintDefinition CreateCompareVariablesConstraint(string leftVariableId, string rightVariableId, string operatorValue)
    {
        var props = new Dictionary<string, JsonElement>
        {
            [ConstraintPropertyNames.LeftVariableId] = ParseJsonElement($"\"{leftVariableId}\""),
            [ConstraintPropertyNames.RightVariableId] = ParseJsonElement($"\"{rightVariableId}\""),
            [ConstraintPropertyNames.Operator] = ParseJsonElement($"\"{operatorValue}\"")
        };
        return CreateConstraint(ConstraintKinds.CompareVariables, props);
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
