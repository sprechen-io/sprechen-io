using System.Text.Json;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormConstraintValidatorFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormConstraintValidatorTestCollection.Name)]
public sealed class FormConstraintValidatorPatternTests
{
    [Fact]
    public void Pattern_WhenValueNotSet_ReturnsTrue()
    {
        var validator = CreateValidator();
        var constraint = CreatePatternConstraint(@"^[A-Z][a-z]+$");

        var result = validator.IsConstraintSatisfied(constraint, "name", DefaultFormValue, isValueSet: false, valueTypeKind: ValueTypeKinds.String);

        Assert.True(result);
    }

    [Fact]
    public void Pattern_WhenValueMatches_ReturnsTrue()
    {
        var validator = CreateValidator(("name", "Max"));
        var constraint = CreatePatternConstraint(@"^[A-Z][a-z]+$");

        var result = validator.IsConstraintSatisfied(constraint, "name", FormValue.FromString("Max"), isValueSet: true, valueTypeKind: ValueTypeKinds.String);

        Assert.True(result);
    }

    [Fact]
    public void Pattern_WhenValueDoesNotMatch_ReturnsFalse()
    {
        var validator = CreateValidator(("name", "max"));
        var constraint = CreatePatternConstraint(@"^[A-Z][a-z]+$");

        var result = validator.IsConstraintSatisfied(constraint, "name", FormValue.FromString("max"), isValueSet: true, valueTypeKind: ValueTypeKinds.String);

        Assert.False(result);
    }

    [Fact]
    public void Pattern_WhenPatternMissing_ReturnsTrue()
    {
        var validator = CreateValidator(("name", "anything"));
        var constraint = CreateConstraint(ConstraintKinds.Pattern); // Ohne pattern-Eigenschaft.

        var result = validator.IsConstraintSatisfied(constraint, "name", FormValue.FromString("anything"), isValueSet: true, valueTypeKind: ValueTypeKinds.String);

        Assert.True(result);
    }

    [Fact]
    public void Pattern_WhenPatternEmpty_ReturnsTrue()
    {
        var validator = CreateValidator(("name", "anything"));
        var constraint = CreatePatternConstraint("");

        var result = validator.IsConstraintSatisfied(constraint, "name", FormValue.FromString("anything"), isValueSet: true, valueTypeKind: ValueTypeKinds.String);

        Assert.True(result);
    }

    [Fact]
    public void Pattern_EmailValidation_Works()
    {
        var validator = CreateValidator(("email", "test@example.com"));
        // Die Hilfsmethode serialisiert das Muster und maskiert dabei umgekehrte Schrägstriche für JSON.
        var constraint = CreatePatternConstraint(@"^[a-zA-Z0-9.+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$");

        var result = validator.IsConstraintSatisfied(constraint, "email", FormValue.FromString("test@example.com"), isValueSet: true, valueTypeKind: ValueTypeKinds.String);

        Assert.True(result);
    }

    [Fact]
    public void Pattern_EmailValidation_RejectsInvalid()
    {
        var validator = CreateValidator(("email", "not-an-email"));
        var constraint = CreatePatternConstraint(@"^[a-zA-Z0-9.+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$");

        var result = validator.IsConstraintSatisfied(constraint, "email", FormValue.FromString("not-an-email"), isValueSet: true, valueTypeKind: ValueTypeKinds.String);

        Assert.False(result);
    }

    private static ConstraintDefinition CreatePatternConstraint(string pattern)
    {
        var props = new Dictionary<string, JsonElement>
        {
            ["pattern"] = JsonSerializer.SerializeToDocument(pattern).RootElement
        };
        return CreateConstraint(ConstraintKinds.Pattern, props);
    }
}
