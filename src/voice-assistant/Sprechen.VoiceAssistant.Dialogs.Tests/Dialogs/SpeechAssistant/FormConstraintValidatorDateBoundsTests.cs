using System.Text.Json;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormConstraintValidatorFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormConstraintValidatorTestCollection.Name)]
public sealed class FormConstraintValidatorDateBoundsTests
{
    [Fact]
    public void DateMin_WhenDateMeetsMinimum_ReturnsTrue()
    {
        var validator = CreateValidator(("appointment", "2026-04-10"));
        var constraint = CreateDateMinConstraint("2026-04-01");

        var result = validator.IsConstraintSatisfied(constraint, "appointment", FormValue.FromString("2026-04-10"), isValueSet: true, valueTypeKind: ValueTypeKinds.Date);

        Assert.True(result);
    }

    [Fact]
    public void DateMin_WhenDateBeforeMinimum_ReturnsFalse()
    {
        var validator = CreateValidator(("appointment", "2026-03-31"));
        var constraint = CreateDateMinConstraint("2026-04-01");

        var result = validator.IsConstraintSatisfied(constraint, "appointment", FormValue.FromString("2026-03-31"), isValueSet: true, valueTypeKind: ValueTypeKinds.Date);

        Assert.False(result);
    }

    [Fact]
    public void DateMin_WhenDateIsInvalid_ReturnsFalse()
    {
        var validator = CreateValidator(("appointment", "31.03.2026"));
        var constraint = CreateDateMinConstraint("2026-04-01");

        var result = validator.IsConstraintSatisfied(constraint, "appointment", FormValue.FromString("31.03.2026"), isValueSet: true, valueTypeKind: ValueTypeKinds.Date);

        Assert.False(result);
    }

    [Fact]
    public void DateMax_WhenDateBelowMaximum_ReturnsTrue()
    {
        var validator = CreateValidator(("appointment", "2026-04-10"));
        var constraint = CreateDateMaxConstraint("2026-04-30");

        var result = validator.IsConstraintSatisfied(constraint, "appointment", FormValue.FromString("2026-04-10"), isValueSet: true, valueTypeKind: ValueTypeKinds.Date);

        Assert.True(result);
    }

    [Fact]
    public void DateMax_WhenDateAfterMaximum_ReturnsFalse()
    {
        var validator = CreateValidator(("appointment", "2026-05-01"));
        var constraint = CreateDateMaxConstraint("2026-04-30");

        var result = validator.IsConstraintSatisfied(constraint, "appointment", FormValue.FromString("2026-05-01"), isValueSet: true, valueTypeKind: ValueTypeKinds.Date);

        Assert.False(result);
    }

    [Fact]
    public void DateMax_WhenMaximumMissing_ReturnsTrue()
    {
        var validator = CreateValidator(("appointment", "2026-04-10"));
        var constraint = CreateConstraint(ConstraintKinds.DateMax);

        var result = validator.IsConstraintSatisfied(constraint, "appointment", FormValue.FromString("2026-04-10"), isValueSet: true, valueTypeKind: ValueTypeKinds.Date);

        Assert.True(result);
    }

    [Fact]
    public void DateRange_WhenDateInsideBounds_ReturnsTrue()
    {
        var validator = CreateValidator(("appointment", "2026-04-15"));
        var constraint = CreateDateRangeConstraint("2026-04-01", "2026-04-30");

        var result = validator.IsConstraintSatisfied(constraint, "appointment", FormValue.FromString("2026-04-15"), isValueSet: true, valueTypeKind: ValueTypeKinds.Date);

        Assert.True(result);
    }

    [Fact]
    public void DateRange_WhenDateBeforeMinimum_ReturnsFalse()
    {
        var validator = CreateValidator(("appointment", "2026-03-31"));
        var constraint = CreateDateRangeConstraint("2026-04-01", "2026-04-30");

        var result = validator.IsConstraintSatisfied(constraint, "appointment", FormValue.FromString("2026-03-31"), isValueSet: true, valueTypeKind: ValueTypeKinds.Date);

        Assert.False(result);
    }

    [Fact]
    public void DateRange_WhenDateAtBoundary_ReturnsTrue()
    {
        var validator = CreateValidator(("appointment", "2026-04-30"));
        var constraint = CreateDateRangeConstraint("2026-04-01", "2026-04-30");

        var result = validator.IsConstraintSatisfied(constraint, "appointment", FormValue.FromString("2026-04-30"), isValueSet: true, valueTypeKind: ValueTypeKinds.Date);

        Assert.True(result);
    }

    private static ConstraintDefinition CreateDateMinConstraint(string minDate)
    {
        var props = new Dictionary<string, JsonElement>
        {
            [ConstraintPropertyNames.MinDate] = ParseJsonElement($"\"{minDate}\"")
        };
        return CreateConstraint(ConstraintKinds.DateMin, props);
    }

    private static ConstraintDefinition CreateDateMaxConstraint(string maxDate)
    {
        var props = new Dictionary<string, JsonElement>
        {
            [ConstraintPropertyNames.MaxDate] = ParseJsonElement($"\"{maxDate}\"")
        };
        return CreateConstraint(ConstraintKinds.DateMax, props);
    }

    private static ConstraintDefinition CreateDateRangeConstraint(string minDate, string maxDate)
    {
        var props = new Dictionary<string, JsonElement>
        {
            [ConstraintPropertyNames.MinDate] = ParseJsonElement($"\"{minDate}\""),
            [ConstraintPropertyNames.MaxDate] = ParseJsonElement($"\"{maxDate}\"")
        };
        return CreateConstraint(ConstraintKinds.DateRange, props);
    }
}
