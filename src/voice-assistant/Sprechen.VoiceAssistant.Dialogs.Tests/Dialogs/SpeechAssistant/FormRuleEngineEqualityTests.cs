using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormRuleEngineTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormRuleEngineTestCollection.Name)]
public sealed class FormRuleEngineEqualityTests
{
    [Fact]
    public void EvaluateExpression_Equals_SameString_ReturnsTrue()
    {
        var values = new Dictionary<string, FormValue>
        {
            ["name"] = FormValue.FromString("Max")
        };
        var engine = CreateEngine(values);

        var expression = ParseJson("""
            {
                "kind": "equals",
                "left": { "kind": "var", "variableId": "name" },
                "right": { "kind": "const", "value": "Max" }
            }
            """);

        Assert.True(engine.EvaluateExpression(expression));
    }

    [Fact]
    public void EvaluateExpression_Equals_DifferentString_ReturnsFalse()
    {
        var values = new Dictionary<string, FormValue>
        {
            ["name"] = FormValue.FromString("Max")
        };
        var engine = CreateEngine(values);

        var expression = ParseJson("""
            {
                "kind": "equals",
                "left": { "kind": "var", "variableId": "name" },
                "right": { "kind": "const", "value": "Anna" }
            }
            """);

        Assert.False(engine.EvaluateExpression(expression));
    }

    [Fact]
    public void EvaluateExpression_Equals_SameInteger_ReturnsTrue()
    {
        var values = new Dictionary<string, FormValue>
        {
            ["age"] = FormValue.FromInteger(42)
        };
        var engine = CreateEngine(values);

        var expression = ParseJson("""
            {
                "kind": "equals",
                "left": { "kind": "var", "variableId": "age" },
                "right": { "kind": "const", "value": 42 }
            }
            """);

        Assert.True(engine.EvaluateExpression(expression));
    }

    [Fact]
    public void EvaluateExpression_Equals_SameBoolean_ReturnsTrue()
    {
        var values = new Dictionary<string, FormValue>
        {
            ["active"] = FormValue.FromBoolean(true)
        };
        var engine = CreateEngine(values);

        var expression = ParseJson("""
            {
                "kind": "equals",
                "left": { "kind": "var", "variableId": "active" },
                "right": { "kind": "const", "value": true }
            }
            """);

        Assert.True(engine.EvaluateExpression(expression));
    }

    [Fact]
    public void EvaluateExpression_Equals_TwoVariables_ReturnsTrue()
    {
        var values = new Dictionary<string, FormValue>
        {
            ["a"] = FormValue.FromString("same"),
            ["b"] = FormValue.FromString("same")
        };
        var engine = CreateEngine(values);

        var expression = ParseJson("""
            {
                "kind": "equals",
                "left": { "kind": "var", "variableId": "a" },
                "right": { "kind": "var", "variableId": "b" }
            }
            """);

        Assert.True(engine.EvaluateExpression(expression));
    }

    [Fact]
    public void EvaluateExpression_Equals_MissingVariable_ReturnsFalse()
    {
        var engine = CreateEngine();

        var expression = ParseJson("""
            {
                "kind": "equals",
                "left": { "kind": "var", "variableId": "missing" },
                "right": { "kind": "const", "value": "test" }
            }
            """);

        Assert.False(engine.EvaluateExpression(expression));
    }

    [Fact]
    public void EvaluateExpression_Equals_MissingLeft_ReturnsFalse()
    {
        var engine = CreateEngine();

        var expression = ParseJson("""
            {
                "kind": "equals",
                "right": { "kind": "const", "value": "test" }
            }
            """);

        Assert.False(engine.EvaluateExpression(expression));
    }
}
