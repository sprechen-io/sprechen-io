using System.Collections.Immutable;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormConstraintValidatorFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormConstraintValidatorTestCollection.Name)]
public sealed class FormConstraintValidatorRequiredTests
{
    [Fact]
    public void Required_WhenValueNotSet_ReturnsFalse()
    {
        var validator = CreateValidator();
        var constraint = CreateRequiredConstraint();

        var result = validator.IsConstraintSatisfied(constraint, "firstName", DefaultFormValue, isValueSet: false, valueTypeKind: ValueTypeKinds.String);

        Assert.False(result);
    }

    [Fact]
    public void Required_WhenValueSetAndNotEmpty_ReturnsTrue()
    {
        var validator = CreateValidator(("firstName", "Max"));
        var constraint = CreateRequiredConstraint();

        var result = validator.IsConstraintSatisfied(constraint, "firstName", FormValue.FromString("Max"), isValueSet: true, valueTypeKind: ValueTypeKinds.String);

        Assert.True(result);
    }

    [Fact]
    public void Required_WhenValueSetButEmpty_ReturnsFalse()
    {
        var validator = CreateValidator(("firstName", ""));
        var constraint = CreateRequiredConstraint();

        var result = validator.IsConstraintSatisfied(constraint, "firstName", FormValue.FromString(""), isValueSet: true, valueTypeKind: ValueTypeKinds.String);

        Assert.False(result);
    }

    [Fact]
    public void Required_WhenValueSetButWhitespace_ReturnsFalse()
    {
        var validator = CreateValidator(("firstName", "   "));
        var constraint = CreateRequiredConstraint();

        var result = validator.IsConstraintSatisfied(constraint, "firstName", FormValue.FromString("   "), isValueSet: true, valueTypeKind: ValueTypeKinds.String);

        Assert.False(result);
    }

    [Fact]
    public void Required_WhenBooleanValueSet_ReturnsTrue()
    {
        var validator = CreateValidator(("agreed", "true"));
        var constraint = CreateRequiredConstraint();

        var result = validator.IsConstraintSatisfied(constraint, "agreed", FormValue.FromBoolean(true), isValueSet: true, valueTypeKind: ValueTypeKinds.Boolean);

        Assert.True(result);
    }

    [Fact]
    public void Required_WhenIntegerValueSet_ReturnsTrue()
    {
        var validator = CreateValidator(("count", "42"));
        var constraint = CreateRequiredConstraint();

        var result = validator.IsConstraintSatisfied(constraint, "count", FormValue.FromInteger(42), isValueSet: true, valueTypeKind: ValueTypeKinds.Integer);

        Assert.True(result);
    }

    [Fact]
    public void Required_WhenSetValueNonEmpty_ReturnsTrue()
    {
        var validator = CreateValidator(("colors", "red|blue"));
        var constraint = CreateRequiredConstraint();
        var setValue = FormValue.FromSet(ImmutableArray.Create("red", "blue"));

        var result = validator.IsConstraintSatisfied(constraint, "colors", setValue, isValueSet: true, valueTypeKind: ValueTypeKinds.Set);

        Assert.True(result);
    }

    [Fact]
    public void Required_WhenSetValueEmpty_ReturnsFalse()
    {
        var validator = CreateValidator(("colors", ""));
        var constraint = CreateRequiredConstraint();
        var setValue = FormValue.FromSet(ImmutableArray<string>.Empty);

        var result = validator.IsConstraintSatisfied(constraint, "colors", setValue, isValueSet: true, valueTypeKind: ValueTypeKinds.Set);

        Assert.False(result);
    }

    private static ConstraintDefinition CreateRequiredConstraint()
    {
        return CreateConstraint(ConstraintKinds.Required);
    }
}
