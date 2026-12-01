using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormRuleEngineTestFixture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormRuleTestExpression;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormRuleEngineTestCollection.Name)]
public sealed class FormRuleEngineEqualityTests
{
    [Fact]
    public void EvaluateExpression_Equals_SameString_ReturnsTrue()
    {
        var result = EvaluateExpression(
            Equal(Variable("name"), Constant("Max")),
            new() { ["name"] = FormValue.FromString("Max") });

        Assert.True(result);
    }

    [Fact]
    public void EvaluateExpression_Equals_DifferentString_ReturnsFalse()
    {
        var result = EvaluateExpression(
            Equal(Variable("name"), Constant("Anna")),
            new() { ["name"] = FormValue.FromString("Max") });

        Assert.False(result);
    }

    [Fact]
    public void EvaluateExpression_Equals_SameInteger_ReturnsTrue()
    {
        var result = EvaluateExpression(
            Equal(Variable("age"), Constant(42)),
            new() { ["age"] = FormValue.FromInteger(42) });

        Assert.True(result);
    }

    [Fact]
    public void EvaluateExpression_Equals_SameBoolean_ReturnsTrue()
    {
        var result = EvaluateExpression(
            Equal(Variable("active"), Constant(true)),
            new() { ["active"] = FormValue.FromBoolean(true) });

        Assert.True(result);
    }

    [Fact]
    public void EvaluateExpression_Equals_TwoVariables_ReturnsTrue()
    {
        var result = EvaluateExpression(Equal(Variable("a"), Variable("b")), new()
        {
            ["a"] = FormValue.FromString("same"),
            ["b"] = FormValue.FromString("same")
        });

        Assert.True(result);
    }

    [Fact]
    public void EvaluateExpression_Equals_MissingVariable_ReturnsFalse()
    {
        var result = EvaluateExpression(Equal(Variable("missing"), Constant("test")));

        Assert.False(result);
    }

    [Fact]
    public void EvaluateExpression_Equals_MissingLeft_ReturnsFalse()
    {
        var result = EvaluateExpression("""
            {
                "kind": "equals",
                "right": { "kind": "const", "value": "test" }
            }
            """);

        Assert.False(result);
    }
}
