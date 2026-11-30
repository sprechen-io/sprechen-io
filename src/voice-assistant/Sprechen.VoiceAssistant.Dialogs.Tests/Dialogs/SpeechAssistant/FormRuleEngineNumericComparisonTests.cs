using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormRuleEngineTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormRuleEngineTestCollection.Name)]
public sealed class FormRuleEngineNumericComparisonTests
{
    [Fact]
    public void EvaluateExpression_Compare_GreaterThan_ReturnsTrue()
    {
        var values = new Dictionary<string, FormValue>
        {
            ["age"] = FormValue.FromInteger(42)
        };
        var engine = CreateEngine(values);

        var expression = ParseJson("""
            {
                "kind": "compare",
                "operator": "gt",
                "left": { "kind": "var", "variableId": "age" },
                "right": { "kind": "const", "value": 18 }
            }
            """);

        Assert.True(engine.EvaluateExpression(expression));
    }

    [Fact]
    public void EvaluateExpression_Compare_LessThan_ReturnsFalse()
    {
        var values = new Dictionary<string, FormValue>
        {
            ["age"] = FormValue.FromInteger(42)
        };
        var engine = CreateEngine(values);

        var expression = ParseJson("""
            {
                "kind": "compare",
                "operator": "lt",
                "left": { "kind": "var", "variableId": "age" },
                "right": { "kind": "const", "value": 18 }
            }
            """);

        Assert.False(engine.EvaluateExpression(expression));
    }

    [Fact]
    public void EvaluateExpression_Compare_EqualWithGte_ReturnsTrue()
    {
        var values = new Dictionary<string, FormValue>
        {
            ["age"] = FormValue.FromInteger(42)
        };
        var engine = CreateEngine(values);

        var expression = ParseJson("""
            {
                "kind": "compare",
                "operator": "gte",
                "left": { "kind": "var", "variableId": "age" },
                "right": { "kind": "const", "value": 42 }
            }
            """);

        Assert.True(engine.EvaluateExpression(expression));
    }

    [Fact]
    public void EvaluateExpression_Compare_NonIntegerOperand_ReturnsFalse()
    {
        var values = new Dictionary<string, FormValue>
        {
            ["name"] = FormValue.FromString("Max")
        };
        var engine = CreateEngine(values);

        var expression = ParseJson("""
            {
                "kind": "compare",
                "operator": "eq",
                "left": { "kind": "var", "variableId": "name" },
                "right": { "kind": "const", "value": "Max" }
            }
            """);

        Assert.False(engine.EvaluateExpression(expression));
    }
}
