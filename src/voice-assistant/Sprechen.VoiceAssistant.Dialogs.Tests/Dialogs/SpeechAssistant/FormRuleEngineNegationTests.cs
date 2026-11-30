using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormRuleEngineTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormRuleEngineTestCollection.Name)]
public sealed class FormRuleEngineNegationTests
{
    [Fact]
    public void EvaluateExpression_Not_InvertsTrue()
    {
        var values = new Dictionary<string, FormValue>
        {
            ["a"] = FormValue.FromBoolean(true)
        };
        var engine = CreateEngine(values);

        var expression = ParseJson("""
            {
                "kind": "not",
                "expression": { "kind": "isSet", "variableId": "a" }
            }
            """);

        Assert.False(engine.EvaluateExpression(expression));
    }

    [Fact]
    public void EvaluateExpression_Not_InvertsFalse()
    {
        var engine = CreateEngine();

        var expression = ParseJson("""
            {
                "kind": "not",
                "expression": { "kind": "isSet", "variableId": "a" }
            }
            """);

        Assert.True(engine.EvaluateExpression(expression));
    }

    [Fact]
    public void EvaluateExpression_Not_MissingExpression_ReturnsFalse()
    {
        var engine = CreateEngine();
        var expression = ParseJson("""{ "kind": "not" }""");

        Assert.False(engine.EvaluateExpression(expression));
    }

    [Fact]
    public void EvaluateExpression_NotWithEquals_EvaluatesCorrectly()
    {
        var values = new Dictionary<string, FormValue>
        {
            ["status"] = FormValue.FromString("active")
        };
        var engine = CreateEngine(values);

        // NOT (status == "inactive")
        var expression = ParseJson("""
            {
                "kind": "not",
                "expression": {
                    "kind": "equals",
                    "left": { "kind": "var", "variableId": "status" },
                    "right": { "kind": "const", "value": "inactive" }
                }
            }
            """);

        Assert.True(engine.EvaluateExpression(expression));
    }

    [Fact]
    public void EvaluateExpression_DeeplyNested_EvaluatesCorrectly()
    {
        var values = new Dictionary<string, FormValue>
        {
            ["x"] = FormValue.FromInteger(5)
        };
        var engine = CreateEngine(values);

        // NOT (NOT (x == 5)) = NOT (NOT true) = NOT false = true
        var expression = ParseJson("""
            {
                "kind": "not",
                "expression": {
                    "kind": "not",
                    "expression": {
                        "kind": "equals",
                        "left": { "kind": "var", "variableId": "x" },
                        "right": { "kind": "const", "value": 5 }
                    }
                }
            }
            """);

        Assert.True(engine.EvaluateExpression(expression));
    }
}
