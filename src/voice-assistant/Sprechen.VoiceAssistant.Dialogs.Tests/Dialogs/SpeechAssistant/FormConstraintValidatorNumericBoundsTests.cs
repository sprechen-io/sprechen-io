using System.Text.Json;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormConstraintValidatorFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormConstraintValidatorTestCollection.Name)]
public sealed class FormConstraintValidatorNumericBoundsTests
{
    [Fact]
    public void Min_WhenValueMeetsMinimum_ReturnsTrue()
    {
        var validator = CreateValidator(("count", "42"));
        var constraint = CreateMinConstraint(18);

        var result = validator.IsConstraintSatisfied(constraint, "count", FormValue.FromInteger(42), isValueSet: true, valueTypeKind: ValueTypeKinds.Integer);

        Assert.True(result);
    }

    [Fact]
    public void Min_WhenValueBelowMinimum_ReturnsFalse()
    {
        var validator = CreateValidator(("count", "16"));
        var constraint = CreateMinConstraint(18);

        var result = validator.IsConstraintSatisfied(constraint, "count", FormValue.FromInteger(16), isValueSet: true, valueTypeKind: ValueTypeKinds.Integer);

        Assert.False(result);
    }

    [Fact]
    public void Min_WhenMinimumMissing_ReturnsTrue()
    {
        var validator = CreateValidator(("count", "42"));
        var constraint = CreateConstraint(ConstraintKinds.Min);

        var result = validator.IsConstraintSatisfied(constraint, "count", FormValue.FromInteger(42), isValueSet: true, valueTypeKind: ValueTypeKinds.Integer);

        Assert.True(result);
    }

    [Fact]
    public void Max_WhenValueBelowMaximum_ReturnsTrue()
    {
        var validator = CreateValidator(("count", "16"));
        var constraint = CreateMaxConstraint(18);

        var result = validator.IsConstraintSatisfied(constraint, "count", FormValue.FromInteger(16), isValueSet: true, valueTypeKind: ValueTypeKinds.Integer);

        Assert.True(result);
    }

    [Fact]
    public void Max_WhenValueAboveMaximum_ReturnsFalse()
    {
        var validator = CreateValidator(("count", "42"));
        var constraint = CreateMaxConstraint(18);

        var result = validator.IsConstraintSatisfied(constraint, "count", FormValue.FromInteger(42), isValueSet: true, valueTypeKind: ValueTypeKinds.Integer);

        Assert.False(result);
    }

    [Fact]
    public void Max_WhenMaximumMissing_ReturnsTrue()
    {
        var validator = CreateValidator(("count", "16"));
        var constraint = CreateConstraint(ConstraintKinds.Max);

        var result = validator.IsConstraintSatisfied(constraint, "count", FormValue.FromInteger(16), isValueSet: true, valueTypeKind: ValueTypeKinds.Integer);

        Assert.True(result);
    }

    [Fact]
    public void Range_WhenValueInsideBounds_ReturnsTrue()
    {
        var validator = CreateValidator(("count", "5"));
        var constraint = CreateRangeConstraint(1, 10);

        var result = validator.IsConstraintSatisfied(constraint, "count", FormValue.FromInteger(5), isValueSet: true, valueTypeKind: ValueTypeKinds.Integer);

        Assert.True(result);
    }

    [Fact]
    public void Range_WhenValueBelowMinimum_ReturnsFalse()
    {
        var validator = CreateValidator(("count", "0"));
        var constraint = CreateRangeConstraint(1, 10);

        var result = validator.IsConstraintSatisfied(constraint, "count", FormValue.FromInteger(0), isValueSet: true, valueTypeKind: ValueTypeKinds.Integer);

        Assert.False(result);
    }

    [Fact]
    public void Range_WhenValueAboveMaximum_ReturnsFalse()
    {
        var validator = CreateValidator(("count", "11"));
        var constraint = CreateRangeConstraint(1, 10);

        var result = validator.IsConstraintSatisfied(constraint, "count", FormValue.FromInteger(11), isValueSet: true, valueTypeKind: ValueTypeKinds.Integer);

        Assert.False(result);
    }

    private static ConstraintDefinition CreateMinConstraint(int min)
    {
        var props = new Dictionary<string, JsonElement>
        {
            [ConstraintPropertyNames.Min] = ParseJsonElement(min.ToString())
        };
        return CreateConstraint(ConstraintKinds.Min, props);
    }

    private static ConstraintDefinition CreateMaxConstraint(int max)
    {
        var props = new Dictionary<string, JsonElement>
        {
            [ConstraintPropertyNames.Max] = ParseJsonElement(max.ToString())
        };
        return CreateConstraint(ConstraintKinds.Max, props);
    }

    private static ConstraintDefinition CreateRangeConstraint(int min, int max)
    {
        var props = new Dictionary<string, JsonElement>
        {
            [ConstraintPropertyNames.Min] = ParseJsonElement(min.ToString()),
            [ConstraintPropertyNames.Max] = ParseJsonElement(max.ToString())
        };
        return CreateConstraint(ConstraintKinds.Range, props);
    }
}
