using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormConstraintBoundaryFixture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormConstraintValidatorFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormConstraintValidatorTestCollection.Name)]
public sealed class FormConstraintValidatorNumericComparisonTests
{
    [Fact]
    public void Compare_WhenOperatorMatches_ReturnsTrue()
    {
        var constraint = CreateCompareConstraint("gte", "42");

        var result = EvaluateCount(constraint, 42);

        Assert.True(result);
    }

    [Fact]
    public void Compare_WhenOperatorDoesNotMatch_ReturnsFalse()
    {
        var constraint = CreateCompareConstraint("gt", "42");

        var result = EvaluateCount(constraint, 41);

        Assert.False(result);
    }

    [Fact]
    public void Compare_WhenValueIsNotInteger_ReturnsFalse()
    {
        var constraint = CreateCompareConstraint("eq", "\"Max\"");

        var result = EvaluateText(constraint, "name", "Max");

        Assert.False(result);
    }

    private static ConstraintDefinition CreateCompareConstraint(string operatorValue, string jsonLiteral)
        => CreateConstraintWithProperties(ConstraintKinds.Compare,
            (ConstraintPropertyNames.Operator, ParseJsonElement($"\"{operatorValue}\"")),
            (ConstraintPropertyNames.Value, ParseJsonElement(jsonLiteral)));
}
