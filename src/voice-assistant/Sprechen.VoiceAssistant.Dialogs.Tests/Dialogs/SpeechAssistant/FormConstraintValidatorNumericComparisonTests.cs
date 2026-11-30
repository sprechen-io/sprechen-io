using System.Text.Json;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormConstraintValidatorFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormConstraintValidatorTestCollection.Name)]
public sealed class FormConstraintValidatorNumericComparisonTests
{
    [Fact]
    public void Compare_WhenOperatorMatches_ReturnsTrue()
    {
        var validator = CreateValidator(("count", "42"));
        var constraint = CreateCompareConstraint("gte", "42");

        var result = validator.IsConstraintSatisfied(constraint, "count", FormValue.FromInteger(42), isValueSet: true, valueTypeKind: ValueTypeKinds.Integer);

        Assert.True(result);
    }

    [Fact]
    public void Compare_WhenOperatorDoesNotMatch_ReturnsFalse()
    {
        var validator = CreateValidator(("count", "41"));
        var constraint = CreateCompareConstraint("gt", "42");

        var result = validator.IsConstraintSatisfied(constraint, "count", FormValue.FromInteger(41), isValueSet: true, valueTypeKind: ValueTypeKinds.Integer);

        Assert.False(result);
    }

    [Fact]
    public void Compare_WhenValueIsNotInteger_ReturnsFalse()
    {
        var validator = CreateValidator(("name", "Max"));
        var constraint = CreateCompareConstraint("eq", "\"Max\"");

        var result = validator.IsConstraintSatisfied(constraint, "name", FormValue.FromString("Max"), isValueSet: true, valueTypeKind: ValueTypeKinds.String);

        Assert.False(result);
    }

    private static ConstraintDefinition CreateCompareConstraint(string operatorValue, string jsonLiteral)
    {
        var props = new Dictionary<string, JsonElement>
        {
            [ConstraintPropertyNames.Operator] = ParseJsonElement($"\"{operatorValue}\""),
            [ConstraintPropertyNames.Value] = ParseJsonElement(jsonLiteral)
        };
        return CreateConstraint(ConstraintKinds.Compare, props);
    }
}
