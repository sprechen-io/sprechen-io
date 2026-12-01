using System.Text.Json;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormConstraintBoundaryFixture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormConstraintValidatorFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormConstraintValidatorTestCollection.Name)]
public sealed class FormConstraintValidatorPatternTests
{
    [Fact]
    public void Pattern_WhenValueNotSet_ReturnsTrue()
    {
        var constraint = CreatePatternConstraint(@"^[A-Z][a-z]+$");

        var result = EvaluateUnsetText(constraint, "name");

        Assert.True(result);
    }

    [Fact]
    public void Pattern_WhenValueMatches_ReturnsTrue()
    {
        var constraint = CreatePatternConstraint(@"^[A-Z][a-z]+$");

        var result = EvaluateText(constraint, "name", "Max");

        Assert.True(result);
    }

    [Fact]
    public void Pattern_WhenValueDoesNotMatch_ReturnsFalse()
    {
        var constraint = CreatePatternConstraint(@"^[A-Z][a-z]+$");

        var result = EvaluateText(constraint, "name", "max");

        Assert.False(result);
    }

    [Fact]
    public void Pattern_WhenPatternMissing_ReturnsTrue()
    {
        var constraint = CreateConstraint(ConstraintKinds.Pattern); // Ohne pattern-Eigenschaft.

        var result = EvaluateText(constraint, "name", "anything");

        Assert.True(result);
    }

    [Fact]
    public void Pattern_WhenPatternEmpty_ReturnsTrue()
    {
        var constraint = CreatePatternConstraint("");

        var result = EvaluateText(constraint, "name", "anything");

        Assert.True(result);
    }

    [Fact]
    public void Pattern_EmailValidation_Works()
    {
        // Die Hilfsmethode serialisiert das Muster und maskiert dabei umgekehrte Schrägstriche für JSON.
        var constraint = CreatePatternConstraint(@"^[a-zA-Z0-9.+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$");

        var result = EvaluateText(constraint, "email", "test@example.com");

        Assert.True(result);
    }

    [Fact]
    public void Pattern_EmailValidation_RejectsInvalid()
    {
        var constraint = CreatePatternConstraint(@"^[a-zA-Z0-9.+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$");

        var result = EvaluateText(constraint, "email", "not-an-email");

        Assert.False(result);
    }

    private static ConstraintDefinition CreatePatternConstraint(string pattern)
        => CreateConstraintWithProperties(ConstraintKinds.Pattern,
            (ConstraintPropertyNames.Pattern, JsonSerializer.SerializeToElement(pattern)));
}
