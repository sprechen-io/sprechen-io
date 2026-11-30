namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormConstraintValidatorTestCollection.Name)]
public sealed class FormConstraintValidatorTargetTests
{
    [Fact]
    public void IsConstraintRelevantToField_WhenTargetKindIsField_AndFieldIdMatches_ReturnsTrue()
    {
        var constraint = CreateConstraintWithTarget(TargetKinds.Field, "firstNameField", null);

        var result = FormConstraintValidator.IsConstraintRelevantToField(constraint, "firstNameField", "firstNameVar");

        Assert.True(result);
    }

    [Fact]
    public void IsConstraintRelevantToField_WhenTargetKindIsField_AndFieldIdDiffers_ReturnsFalse()
    {
        var constraint = CreateConstraintWithTarget(TargetKinds.Field, "lastNameField", null);

        var result = FormConstraintValidator.IsConstraintRelevantToField(constraint, "firstNameField", "firstNameVar");

        Assert.False(result);
    }

    [Fact]
    public void IsConstraintRelevantToField_WhenTargetKindIsVariable_AndVariableIdMatches_ReturnsTrue()
    {
        var constraint = CreateConstraintWithTarget(TargetKinds.Variable, null, "firstNameVar");

        var result = FormConstraintValidator.IsConstraintRelevantToField(constraint, "firstNameField", "firstNameVar");

        Assert.True(result);
    }

    [Fact]
    public void IsConstraintRelevantToField_WhenTargetKindIsVariable_AndVariableIdDiffers_ReturnsFalse()
    {
        var constraint = CreateConstraintWithTarget(TargetKinds.Variable, null, "lastNameVar");

        var result = FormConstraintValidator.IsConstraintRelevantToField(constraint, "firstNameField", "firstNameVar");

        Assert.False(result);
    }

    [Fact]
    public void IsConstraintRelevantToField_WhenTargetKindIsForm_ReturnsTrue()
    {
        var constraint = CreateConstraintWithTarget(TargetKinds.Form, null, null);

        var result = FormConstraintValidator.IsConstraintRelevantToField(constraint, "firstNameField", "firstNameVar");

        Assert.True(result);
    }

    [Fact]
    public void IsConstraintRelevantToField_WhenTargetKindIsUnknown_ReturnsFalse()
    {
        var constraint = CreateConstraintWithTarget("unsupportedKind", null, null);

        var result = FormConstraintValidator.IsConstraintRelevantToField(constraint, "fieldId", "variableId");

        Assert.False(result);
    }

    private static ConstraintDefinition CreateConstraintWithTarget(string targetKind, string? fieldId, string? variableId)
    {
        return new ConstraintDefinition
        {
            ConstraintId = "test-constraint",
            Kind = ConstraintKind.Required,
            Target = new ConstraintTargetRef { Kind = targetKind, FieldId = string.IsNullOrWhiteSpace(fieldId) ? null : FieldId.From(fieldId), VariableId = string.IsNullOrWhiteSpace(variableId) ? null : VariableId.From(variableId) },
            Severity = ConstraintSeverity.Error
        };
    }
}
