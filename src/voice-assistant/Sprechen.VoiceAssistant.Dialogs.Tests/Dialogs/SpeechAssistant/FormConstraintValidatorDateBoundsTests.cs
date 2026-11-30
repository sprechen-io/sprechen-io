using System.Text.Json;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormConstraintBoundaryFixture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormConstraintValidatorFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormConstraintValidatorTestCollection.Name)]
public sealed class FormConstraintValidatorDateBoundsTests
{
    [Fact]
    public void DateMin_WhenDateMeetsMinimum_ReturnsTrue()
    {
        var constraint = CreateDateMinConstraint("2026-04-01");

        var result = EvaluateDate(constraint, "2026-04-10");

        Assert.True(result);
    }

    [Fact]
    public void DateMin_WhenDateBeforeMinimum_ReturnsFalse()
    {
        var constraint = CreateDateMinConstraint("2026-04-01");

        var result = EvaluateDate(constraint, "2026-03-31");

        Assert.False(result);
    }

    [Fact]
    public void DateMin_WhenDateIsInvalid_ReturnsFalse()
    {
        var constraint = CreateDateMinConstraint("2026-04-01");

        var result = EvaluateDate(constraint, "31.03.2026");

        Assert.False(result);
    }

    [Fact]
    public void DateMax_WhenDateBelowMaximum_ReturnsTrue()
    {
        var constraint = CreateDateMaxConstraint("2026-04-30");

        var result = EvaluateDate(constraint, "2026-04-10");

        Assert.True(result);
    }

    [Fact]
    public void DateMax_WhenDateAfterMaximum_ReturnsFalse()
    {
        var constraint = CreateDateMaxConstraint("2026-04-30");

        var result = EvaluateDate(constraint, "2026-05-01");

        Assert.False(result);
    }

    [Fact]
    public void DateMax_WhenMaximumMissing_ReturnsTrue()
    {
        var constraint = CreateConstraint(ConstraintKinds.DateMax);

        var result = EvaluateDate(constraint, "2026-04-10");

        Assert.True(result);
    }

    [Fact]
    public void DateRange_WhenDateInsideBounds_ReturnsTrue()
    {
        var constraint = CreateDateRangeConstraint("2026-04-01", "2026-04-30");

        var result = EvaluateDate(constraint, "2026-04-15");

        Assert.True(result);
    }

    [Fact]
    public void DateRange_WhenDateBeforeMinimum_ReturnsFalse()
    {
        var constraint = CreateDateRangeConstraint("2026-04-01", "2026-04-30");

        var result = EvaluateDate(constraint, "2026-03-31");

        Assert.False(result);
    }

    [Fact]
    public void DateRange_WhenDateAtBoundary_ReturnsTrue()
    {
        var constraint = CreateDateRangeConstraint("2026-04-01", "2026-04-30");

        var result = EvaluateDate(constraint, "2026-04-30");

        Assert.True(result);
    }

    private static bool EvaluateDate(ConstraintDefinition constraint, string date)
        => EvaluateString(constraint, "appointment", date, ValueTypeKinds.Date);

    private static ConstraintDefinition CreateDateMinConstraint(string minDate)
        => CreateConstraintWithProperties(ConstraintKinds.DateMin,
            (ConstraintPropertyNames.MinDate, JsonSerializer.SerializeToElement(minDate)));

    private static ConstraintDefinition CreateDateMaxConstraint(string maxDate)
        => CreateConstraintWithProperties(ConstraintKinds.DateMax,
            (ConstraintPropertyNames.MaxDate, JsonSerializer.SerializeToElement(maxDate)));

    private static ConstraintDefinition CreateDateRangeConstraint(string minDate, string maxDate)
        => CreateConstraintWithProperties(ConstraintKinds.DateRange,
            (ConstraintPropertyNames.MinDate, JsonSerializer.SerializeToElement(minDate)),
            (ConstraintPropertyNames.MaxDate, JsonSerializer.SerializeToElement(maxDate)));
}
