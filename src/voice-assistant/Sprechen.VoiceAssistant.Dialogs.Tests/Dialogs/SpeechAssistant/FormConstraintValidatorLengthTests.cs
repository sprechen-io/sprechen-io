using System.Text.Json;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormConstraintValidatorFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormConstraintValidatorTestCollection.Name)]
public sealed class FormConstraintValidatorLengthTests
{
    [Fact]
    public void MinLength_WhenValueNotSet_ReturnsTrue()
    {
        var validator = CreateValidator();
        var constraint = CreateMinLengthConstraint(5);

        var result = validator.IsConstraintSatisfied(constraint, "password", DefaultFormValue, isValueSet: false, valueTypeKind: ValueTypeKinds.String);

        Assert.True(result);
    }

    [Fact]
    public void MinLength_WhenValueLongerThanMin_ReturnsTrue()
    {
        var validator = CreateValidator(("password", "password123"));
        var constraint = CreateMinLengthConstraint(5);

        var result = validator.IsConstraintSatisfied(constraint, "password", FormValue.FromString("password123"), isValueSet: true, valueTypeKind: ValueTypeKinds.String);

        Assert.True(result);
    }

    [Fact]
    public void MinLength_WhenValueExactlyMin_ReturnsTrue()
    {
        var validator = CreateValidator(("password", "12345"));
        var constraint = CreateMinLengthConstraint(5);

        var result = validator.IsConstraintSatisfied(constraint, "password", FormValue.FromString("12345"), isValueSet: true, valueTypeKind: ValueTypeKinds.String);

        Assert.True(result);
    }

    [Fact]
    public void MinLength_WhenValueShorterThanMin_ReturnsFalse()
    {
        var validator = CreateValidator(("password", "1234"));
        var constraint = CreateMinLengthConstraint(5);

        var result = validator.IsConstraintSatisfied(constraint, "password", FormValue.FromString("1234"), isValueSet: true, valueTypeKind: ValueTypeKinds.String);

        Assert.False(result);
    }

    [Fact]
    public void MinLength_WhenMinLengthMissing_ReturnsTrue()
    {
        var validator = CreateValidator(("password", "x"));
        var constraint = CreateConstraint(ConstraintKinds.MinLength); // Ohne minLength-Eigenschaft.

        var result = validator.IsConstraintSatisfied(constraint, "password", FormValue.FromString("x"), isValueSet: true, valueTypeKind: ValueTypeKinds.String);

        Assert.True(result);
    }

    [Fact]
    public void MaxLength_WhenValueNotSet_ReturnsTrue()
    {
        var validator = CreateValidator();
        var constraint = CreateMaxLengthConstraint(10);

        var result = validator.IsConstraintSatisfied(constraint, "code", DefaultFormValue, isValueSet: false, valueTypeKind: ValueTypeKinds.String);

        Assert.True(result);
    }

    [Fact]
    public void MaxLength_WhenValueShorterThanMax_ReturnsTrue()
    {
        var validator = CreateValidator(("code", "ABC"));
        var constraint = CreateMaxLengthConstraint(10);

        var result = validator.IsConstraintSatisfied(constraint, "code", FormValue.FromString("ABC"), isValueSet: true, valueTypeKind: ValueTypeKinds.String);

        Assert.True(result);
    }

    [Fact]
    public void MaxLength_WhenValueExactlyMax_ReturnsTrue()
    {
        var validator = CreateValidator(("code", "ABCDEFGHIJ"));
        var constraint = CreateMaxLengthConstraint(10);

        var result = validator.IsConstraintSatisfied(constraint, "code", FormValue.FromString("ABCDEFGHIJ"), isValueSet: true, valueTypeKind: ValueTypeKinds.String);

        Assert.True(result);
    }

    [Fact]
    public void MaxLength_WhenValueLongerThanMax_ReturnsFalse()
    {
        var validator = CreateValidator(("code", "ABCDEFGHIJK"));
        var constraint = CreateMaxLengthConstraint(10);

        var result = validator.IsConstraintSatisfied(constraint, "code", FormValue.FromString("ABCDEFGHIJK"), isValueSet: true, valueTypeKind: ValueTypeKinds.String);

        Assert.False(result);
    }

    [Fact]
    public void MaxLength_WhenMaxLengthMissing_ReturnsTrue()
    {
        var validator = CreateValidator(("code", "very long value here"));
        var constraint = CreateConstraint(ConstraintKinds.MaxLength); // Ohne maxLength-Eigenschaft.

        var result = validator.IsConstraintSatisfied(constraint, "code", FormValue.FromString("very long value here"), isValueSet: true, valueTypeKind: ValueTypeKinds.String);

        Assert.True(result);
    }

    private static ConstraintDefinition CreateMinLengthConstraint(int minLength)
    {
        var props = new Dictionary<string, JsonElement>
        {
            ["minLength"] = JsonDocument.Parse(minLength.ToString()).RootElement
        };
        return CreateConstraint(ConstraintKinds.MinLength, props);
    }

    private static ConstraintDefinition CreateMaxLengthConstraint(int maxLength)
    {
        var props = new Dictionary<string, JsonElement>
        {
            ["maxLength"] = JsonDocument.Parse(maxLength.ToString()).RootElement
        };
        return CreateConstraint(ConstraintKinds.MaxLength, props);
    }
}
