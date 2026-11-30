using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormRuleEngineTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormRuleEngineTestCollection.Name)]
public sealed class FormRuleEngineEqualityTests
{
    [Fact]
    public void EvaluateExpression_Equals_SameString_ReturnsTrue()
    {
        var result = EvaluateExpression("""
            {
                "kind": "equals",
                "left": { "kind": "var", "variableId": "name" },
                "right": { "kind": "const", "value": "Max" }
            }
            """, new() { ["name"] = FormValue.FromString("Max") });

        Assert.True(result);
    }

    [Fact]
    public void EvaluateExpression_Equals_DifferentString_ReturnsFalse()
    {
        var result = EvaluateExpression("""
            {
                "kind": "equals",
                "left": { "kind": "var", "variableId": "name" },
                "right": { "kind": "const", "value": "Anna" }
            }
            """, new() { ["name"] = FormValue.FromString("Max") });

        Assert.False(result);
    }

    [Fact]
    public void EvaluateExpression_Equals_SameInteger_ReturnsTrue()
    {
        var result = EvaluateExpression("""
            {
                "kind": "equals",
                "left": { "kind": "var", "variableId": "age" },
                "right": { "kind": "const", "value": 42 }
            }
            """, new() { ["age"] = FormValue.FromInteger(42) });

        Assert.True(result);
    }

    [Fact]
    public void EvaluateExpression_Equals_SameBoolean_ReturnsTrue()
    {
        var result = EvaluateExpression("""
            {
                "kind": "equals",
                "left": { "kind": "var", "variableId": "active" },
                "right": { "kind": "const", "value": true }
            }
            """, new() { ["active"] = FormValue.FromBoolean(true) });

        Assert.True(result);
    }

    [Fact]
    public void EvaluateExpression_Equals_TwoVariables_ReturnsTrue()
    {
        var result = EvaluateExpression("""
            {
                "kind": "equals",
                "left": { "kind": "var", "variableId": "a" },
                "right": { "kind": "var", "variableId": "b" }
            }
            """, new()
        {
            ["a"] = FormValue.FromString("same"),
            ["b"] = FormValue.FromString("same")
        });

        Assert.True(result);
    }

    [Fact]
    public void EvaluateExpression_Equals_MissingVariable_ReturnsFalse()
    {
        var result = EvaluateExpression("""
            {
                "kind": "equals",
                "left": { "kind": "var", "variableId": "missing" },
                "right": { "kind": "const", "value": "test" }
            }
            """);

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
