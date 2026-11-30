using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormRuleEngineTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormRuleEngineTestCollection.Name)]
public sealed class FormRuleEngineAndOrTests
{
    [Fact]
    public void EvaluateExpression_And_AllTrue_ReturnsTrue()
    {
        var values = new Dictionary<string, FormValue>
        {
            ["a"] = FormValue.FromBoolean(true),
            ["b"] = FormValue.FromBoolean(true)
        };
        var engine = CreateEngine(values);

        var expression = ParseJson("""
            {
                "kind": "and",
                "expressions": [
                    { "kind": "isSet", "variableId": "a" },
                    { "kind": "isSet", "variableId": "b" }
                ]
            }
            """);

        Assert.True(engine.EvaluateExpression(expression));
    }

    [Fact]
    public void EvaluateExpression_And_OneFalse_ReturnsFalse()
    {
        var values = new Dictionary<string, FormValue>
        {
            ["a"] = FormValue.FromBoolean(true)
        };
        var engine = CreateEngine(values);

        var expression = ParseJson("""
            {
                "kind": "and",
                "expressions": [
                    { "kind": "isSet", "variableId": "a" },
                    { "kind": "isSet", "variableId": "b" }
                ]
            }
            """);

        Assert.False(engine.EvaluateExpression(expression));
    }

    [Fact]
    public void EvaluateExpression_And_EmptyArray_ReturnsTrue()
    {
        var engine = CreateEngine();
        var expression = ParseJson("""{ "kind": "and", "expressions": [] }""");

        Assert.True(engine.EvaluateExpression(expression));
    }

    [Fact]
    public void EvaluateExpression_And_MissingExpressions_ReturnsFalse()
    {
        var engine = CreateEngine();
        var expression = ParseJson("""{ "kind": "and" }""");

        Assert.False(engine.EvaluateExpression(expression));
    }

    [Fact]
    public void EvaluateExpression_Or_OneTrue_ReturnsTrue()
    {
        var values = new Dictionary<string, FormValue>
        {
            ["a"] = FormValue.FromBoolean(true)
        };
        var engine = CreateEngine(values);

        var expression = ParseJson("""
            {
                "kind": "or",
                "expressions": [
                    { "kind": "isSet", "variableId": "a" },
                    { "kind": "isSet", "variableId": "b" }
                ]
            }
            """);

        Assert.True(engine.EvaluateExpression(expression));
    }

    [Fact]
    public void EvaluateExpression_Or_AllFalse_ReturnsFalse()
    {
        var engine = CreateEngine();

        var expression = ParseJson("""
            {
                "kind": "or",
                "expressions": [
                    { "kind": "isSet", "variableId": "a" },
                    { "kind": "isSet", "variableId": "b" }
                ]
            }
            """);

        Assert.False(engine.EvaluateExpression(expression));
    }

    [Fact]
    public void EvaluateExpression_Or_EmptyArray_ReturnsFalse()
    {
        var engine = CreateEngine();
        var expression = ParseJson("""{ "kind": "or", "expressions": [] }""");

        Assert.False(engine.EvaluateExpression(expression));
    }

    [Fact]
    public void EvaluateExpression_NestedAndOr_EvaluatesCorrectly()
    {
        var values = new Dictionary<string, FormValue>
        {
            ["a"] = FormValue.FromBoolean(true),
            ["c"] = FormValue.FromBoolean(true)
        };
        var engine = CreateEngine(values);

        // (isSet(a) UND isSet(b)) ODER isSet(c) ergibt wahr, weil c gesetzt ist.
        var expression = ParseJson("""
            {
                "kind": "or",
                "expressions": [
                    {
                        "kind": "and",
                        "expressions": [
                            { "kind": "isSet", "variableId": "a" },
                            { "kind": "isSet", "variableId": "b" }
                        ]
                    },
                    { "kind": "isSet", "variableId": "c" }
                ]
            }
            """);

        Assert.True(engine.EvaluateExpression(expression));
    }
}
