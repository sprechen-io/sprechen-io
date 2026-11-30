using System.Text.Json;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormConstraintValidatorFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormConstraintValidatorTestCollection.Name)]
public sealed class FormConstraintValidatorEqualityTests
{
    [Fact]
    public void Equals_WhenValueMatches_ReturnsTrue()
    {
        var validator = CreateValidator(("count", "42"));
        var constraint = CreateValueConstraint(ConstraintKinds.Equals, "42");

        var result = validator.IsConstraintSatisfied(constraint, "count", FormValue.FromInteger(42), isValueSet: true, valueTypeKind: ValueTypeKinds.Integer);

        Assert.True(result);
    }

    [Fact]
    public void Equals_WhenValueDiffers_ReturnsFalse()
    {
        var validator = CreateValidator(("count", "41"));
        var constraint = CreateValueConstraint(ConstraintKinds.Equals, "42");

        var result = validator.IsConstraintSatisfied(constraint, "count", FormValue.FromInteger(41), isValueSet: true, valueTypeKind: ValueTypeKinds.Integer);

        Assert.False(result);
    }

    [Fact]
    public void Equals_WhenValuePropertyMissing_ReturnsTrue()
    {
        var validator = CreateValidator(("count", "41"));
        var constraint = CreateConstraint(ConstraintKinds.Equals);

        var result = validator.IsConstraintSatisfied(constraint, "count", FormValue.FromInteger(41), isValueSet: true, valueTypeKind: ValueTypeKinds.Integer);

        Assert.True(result);
    }

    [Fact]
    public void NotEquals_WhenValueMatches_ReturnsFalse()
    {
        var validator = CreateValidator(("count", "42"));
        var constraint = CreateValueConstraint(ConstraintKinds.NotEquals, "42");

        var result = validator.IsConstraintSatisfied(constraint, "count", FormValue.FromInteger(42), isValueSet: true, valueTypeKind: ValueTypeKinds.Integer);

        Assert.False(result);
    }

    [Fact]
    public void NotEquals_WhenValueDiffers_ReturnsTrue()
    {
        var validator = CreateValidator(("count", "41"));
        var constraint = CreateValueConstraint(ConstraintKinds.NotEquals, "42");

        var result = validator.IsConstraintSatisfied(constraint, "count", FormValue.FromInteger(41), isValueSet: true, valueTypeKind: ValueTypeKinds.Integer);

        Assert.True(result);
    }

    [Fact]
    public void NotEquals_WhenValuePropertyMissing_ReturnsTrue()
    {
        var validator = CreateValidator(("count", "41"));
        var constraint = CreateConstraint(ConstraintKinds.NotEquals);

        var result = validator.IsConstraintSatisfied(constraint, "count", FormValue.FromInteger(41), isValueSet: true, valueTypeKind: ValueTypeKinds.Integer);

        Assert.True(result);
    }

    private static ConstraintDefinition CreateValueConstraint(string kind, string jsonLiteral)
    {
        var props = new Dictionary<string, JsonElement>
        {
            [ConstraintPropertyNames.Value] = ParseJsonElement(jsonLiteral)
        };
        return CreateConstraint(kind, props);
    }
}
