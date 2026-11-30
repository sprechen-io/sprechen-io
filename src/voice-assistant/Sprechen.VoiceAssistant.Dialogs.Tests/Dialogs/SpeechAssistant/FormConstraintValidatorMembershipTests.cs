using System.Text.Json;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormConstraintValidatorFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormConstraintValidatorTestCollection.Name)]
public sealed class FormConstraintValidatorMembershipTests
{
    [Fact]
    public void OneOf_WhenFieldCarriesNoValue_ReturnsTrue()
    {
        // Fehlende Eingaben werden von der Pflichtregel geprüft. OneOf soll dafür keinen
        // zusätzlichen Verstoß melden und dieselbe leere Eingabe nicht doppelt zählen.
        var validator = CreateValidator();
        var constraint = CreateOneOfConstraint("red", "green", "blue");

        var result = validator.IsConstraintSatisfied(constraint, "color", DefaultFormValue, isValueSet: false, valueTypeKind: ValueTypeKinds.Enum);

        Assert.True(result);
    }

    [Fact]
    public void OneOf_WhenValueInList_ReturnsTrue()
    {
        var validator = CreateValidator(("color", "green"));
        var constraint = CreateOneOfConstraint("red", "green", "blue");

        var result = validator.IsConstraintSatisfied(constraint, "color", FormValue.FromString("green"), isValueSet: true, valueTypeKind: ValueTypeKinds.Enum);

        Assert.True(result);
    }

    [Fact]
    public void OneOf_WhenValueNotInList_ReturnsFalse()
    {
        var validator = CreateValidator(("color", "yellow"));
        var constraint = CreateOneOfConstraint("red", "green", "blue");

        var result = validator.IsConstraintSatisfied(constraint, "color", FormValue.FromString("yellow"), isValueSet: true, valueTypeKind: ValueTypeKinds.Enum);

        Assert.False(result);
    }

    [Fact]
    public void OneOf_WhenValuesMissing_ReturnsTrue()
    {
        var validator = CreateValidator(("color", "anything"));
        var constraint = CreateConstraint(ConstraintKinds.OneOf); // Ohne values-Eigenschaft.

        var result = validator.IsConstraintSatisfied(constraint, "color", FormValue.FromString("anything"), isValueSet: true, valueTypeKind: ValueTypeKinds.Enum);

        Assert.True(result);
    }

    [Fact]
    public void OneOf_WithIntegerValues_Works()
    {
        var validator = CreateValidator(("rating", "3"));
        var constraint = CreateOneOfConstraintIntegers(1, 2, 3, 4, 5);

        var result = validator.IsConstraintSatisfied(constraint, "rating", FormValue.FromInteger(3), isValueSet: true, valueTypeKind: ValueTypeKinds.Integer);

        Assert.True(result);
    }

    [Fact]
    public void OneOf_WithIntegerValueNotInList_ReturnsFalse()
    {
        var validator = CreateValidator(("rating", "6"));
        var constraint = CreateOneOfConstraintIntegers(1, 2, 3, 4, 5);

        var result = validator.IsConstraintSatisfied(constraint, "rating", FormValue.FromInteger(6), isValueSet: true, valueTypeKind: ValueTypeKinds.Integer);

        Assert.False(result);
    }

    [Fact]
    public void OneOf_WithBooleanValues_Works()
    {
        var validator = CreateValidator(("agree", "true"));
        var constraint = CreateOneOfConstraintBooleans(true);

        var result = validator.IsConstraintSatisfied(constraint, "agree", FormValue.FromBoolean(true), isValueSet: true, valueTypeKind: ValueTypeKinds.Boolean);

        Assert.True(result);
    }

    private static ConstraintDefinition CreateOneOfConstraint(params string[] values)
    {
        var json = $"[{string.Join(",", values.Select(v => $"\"{v}\""))}]";
        var props = new Dictionary<string, JsonElement>
        {
            ["values"] = JsonDocument.Parse(json).RootElement
        };
        return CreateConstraint(ConstraintKinds.OneOf, props);
    }

    private static ConstraintDefinition CreateOneOfConstraintIntegers(params int[] values)
    {
        var json = $"[{string.Join(",", values)}]";
        var props = new Dictionary<string, JsonElement>
        {
            ["values"] = JsonDocument.Parse(json).RootElement
        };
        return CreateConstraint(ConstraintKinds.OneOf, props);
    }

    private static ConstraintDefinition CreateOneOfConstraintBooleans(params bool[] values)
    {
        var json = $"[{string.Join(",", values.Select(v => v ? "true" : "false"))}]";
        var props = new Dictionary<string, JsonElement>
        {
            ["values"] = JsonDocument.Parse(json).RootElement
        };
        return CreateConstraint(ConstraintKinds.OneOf, props);
    }
}
