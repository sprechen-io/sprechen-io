using System.Text.Json;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormConstraintBoundaryFixture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormConstraintValidatorFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormConstraintValidatorTestCollection.Name)]
public sealed class FormConstraintValidatorNumericBoundsTests
{
    [Fact]
    public void Min_WhenValueMeetsMinimum_ReturnsTrue()
    {
        var constraint = CreateMinConstraint(18);

        var result = EvaluateCount(constraint, 42);

        Assert.True(result);
    }

    [Fact]
    public void Min_WhenValueBelowMinimum_ReturnsFalse()
    {
        var constraint = CreateMinConstraint(18);

        var result = EvaluateCount(constraint, 16);

        Assert.False(result);
    }

    [Fact]
    public void Min_WhenMinimumMissing_ReturnsTrue()
    {
        var constraint = CreateConstraint(ConstraintKinds.Min);

        var result = EvaluateCount(constraint, 42);

        Assert.True(result);
    }

    [Fact]
    public void Max_WhenValueBelowMaximum_ReturnsTrue()
    {
        var constraint = CreateMaxConstraint(18);

        var result = EvaluateCount(constraint, 16);

        Assert.True(result);
    }

    [Fact]
    public void Max_WhenValueAboveMaximum_ReturnsFalse()
    {
        var constraint = CreateMaxConstraint(18);

        var result = EvaluateCount(constraint, 42);

        Assert.False(result);
    }

    [Fact]
    public void Max_WhenMaximumMissing_ReturnsTrue()
    {
        var constraint = CreateConstraint(ConstraintKinds.Max);

        var result = EvaluateCount(constraint, 16);

        Assert.True(result);
    }

    [Fact]
    public void Range_WhenValueInsideBounds_ReturnsTrue()
    {
        var constraint = CreateRangeConstraint(1, 10);

        var result = EvaluateCount(constraint, 5);

        Assert.True(result);
    }

    [Fact]
    public void Range_WhenValueBelowMinimum_ReturnsFalse()
    {
        var constraint = CreateRangeConstraint(1, 10);

        var result = EvaluateCount(constraint, 0);

        Assert.False(result);
    }

    [Fact]
    public void Range_WhenValueAboveMaximum_ReturnsFalse()
    {
        var constraint = CreateRangeConstraint(1, 10);

        var result = EvaluateCount(constraint, 11);

        Assert.False(result);
    }

    private static ConstraintDefinition CreateMinConstraint(int min)
        => CreateConstraintWithProperties(ConstraintKinds.Min,
            (ConstraintPropertyNames.Min, JsonSerializer.SerializeToElement(min)));

    private static ConstraintDefinition CreateMaxConstraint(int max)
        => CreateConstraintWithProperties(ConstraintKinds.Max,
            (ConstraintPropertyNames.Max, JsonSerializer.SerializeToElement(max)));

    private static ConstraintDefinition CreateRangeConstraint(int min, int max)
        => CreateConstraintWithProperties(ConstraintKinds.Range,
            (ConstraintPropertyNames.Min, JsonSerializer.SerializeToElement(min)),
            (ConstraintPropertyNames.Max, JsonSerializer.SerializeToElement(max)));
}
