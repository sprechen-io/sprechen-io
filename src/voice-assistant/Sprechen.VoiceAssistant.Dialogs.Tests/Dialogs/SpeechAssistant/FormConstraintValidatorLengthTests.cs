using System.Text.Json;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormConstraintBoundaryFixture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormConstraintValidatorFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormConstraintValidatorTestCollection.Name)]
public sealed class FormConstraintValidatorLengthTests
{
    [Fact]
    public void MinLength_WhenValueNotSet_ReturnsTrue()
    {
        var constraint = CreateMinLengthConstraint(5);

        var result = EvaluateUnsetText(constraint, "password");

        Assert.True(result);
    }

    [Fact]
    public void MinLength_WhenValueLongerThanMin_ReturnsTrue()
    {
        var constraint = CreateMinLengthConstraint(5);

        var result = EvaluateText(constraint, "password", "password123");

        Assert.True(result);
    }

    [Fact]
    public void MinLength_WhenValueExactlyMin_ReturnsTrue()
    {
        var constraint = CreateMinLengthConstraint(5);

        var result = EvaluateText(constraint, "password", "12345");

        Assert.True(result);
    }

    [Fact]
    public void MinLength_WhenValueShorterThanMin_ReturnsFalse()
    {
        var constraint = CreateMinLengthConstraint(5);

        var result = EvaluateText(constraint, "password", "1234");

        Assert.False(result);
    }

    [Fact]
    public void MinLength_WhenMinLengthMissing_ReturnsTrue()
    {
        var constraint = CreateConstraint(ConstraintKinds.MinLength); // Ohne minLength-Eigenschaft.

        var result = EvaluateText(constraint, "password", "x");

        Assert.True(result);
    }

    [Fact]
    public void MaxLength_WhenValueNotSet_ReturnsTrue()
    {
        var constraint = CreateMaxLengthConstraint(10);

        var result = EvaluateUnsetText(constraint, "code");

        Assert.True(result);
    }

    [Fact]
    public void MaxLength_WhenValueShorterThanMax_ReturnsTrue()
    {
        var constraint = CreateMaxLengthConstraint(10);

        var result = EvaluateText(constraint, "code", "ABC");

        Assert.True(result);
    }

    [Fact]
    public void MaxLength_WhenValueExactlyMax_ReturnsTrue()
    {
        var constraint = CreateMaxLengthConstraint(10);

        var result = EvaluateText(constraint, "code", "ABCDEFGHIJ");

        Assert.True(result);
    }

    [Fact]
    public void MaxLength_WhenValueLongerThanMax_ReturnsFalse()
    {
        var constraint = CreateMaxLengthConstraint(10);

        var result = EvaluateText(constraint, "code", "ABCDEFGHIJK");

        Assert.False(result);
    }

    [Fact]
    public void MaxLength_WhenMaxLengthMissing_ReturnsTrue()
    {
        var constraint = CreateConstraint(ConstraintKinds.MaxLength); // Ohne maxLength-Eigenschaft.

        var result = EvaluateText(constraint, "code", "very long value here");

        Assert.True(result);
    }

    private static ConstraintDefinition CreateMinLengthConstraint(int minLength)
        => CreateConstraintWithProperties(ConstraintKinds.MinLength,
            (ConstraintPropertyNames.MinLength, JsonSerializer.SerializeToElement(minLength)));

    private static ConstraintDefinition CreateMaxLengthConstraint(int maxLength)
        => CreateConstraintWithProperties(ConstraintKinds.MaxLength,
            (ConstraintPropertyNames.MaxLength, JsonSerializer.SerializeToElement(maxLength)));
}
