using System.Text.Json;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormConstraintValidatorFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormConstraintValidatorTestCollection.Name)]
public sealed class FormConstraintValidatorUnsupportedKindTests
{
    [Fact]
    public void UnknownKind_ThrowsInvalidOperationException()
    {
        var validator = CreateValidator(("field", "value"));
        var constraint = CreateConstraint("unknownConstraintKind");

        Assert.Throws<InvalidOperationException>(() => validator.IsConstraintSatisfied(
            constraint,
            "field",
            FormValue.FromString("value"),
            isValueSet: true,
            valueTypeKind: ValueTypeKinds.String));
    }

    [Fact]
    public void CustomConstraint_ThrowsInvalidOperationException()
    {
        var validator = CreateValidator(("field", "value"));
        var constraint = CreateCustomConstraint();

        Assert.Throws<InvalidOperationException>(() => validator.IsConstraintSatisfied(
            constraint,
            "field",
            FormValue.FromString("value"),
            isValueSet: true,
            valueTypeKind: ValueTypeKinds.String));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void MissingOrWhitespaceKind_ThrowsInvalidOperationException(string? kind)
    {
        var validator = CreateValidator(("field", "value"));
        var constraint = CreateConstraint(kind);

        Assert.Throws<InvalidOperationException>(() => validator.IsConstraintSatisfied(
            constraint,
            "field",
            FormValue.FromString("value"),
            isValueSet: true,
            valueTypeKind: ValueTypeKinds.String));
    }

    private static ConstraintDefinition CreateCustomConstraint()
    {
        var props = new Dictionary<string, JsonElement>
        {
            [ConstraintPropertyNames.CustomConstraintName] = ParseJsonElement("\"customRule\"")
        };
        return CreateConstraint(ConstraintKinds.CustomConstraint, props);
    }
}
