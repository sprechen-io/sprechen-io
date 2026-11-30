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

        var result = EvaluateExpression("""
            {
                "kind": "and",
                "expressions": [
                    { "kind": "isSet", "variableId": "a" },
                    { "kind": "isSet", "variableId": "b" }
                ]
            }
            """, values);

        Assert.True(result);
    }

    [Fact]
    public void EvaluateExpression_And_OneFalse_ReturnsFalse()
    {
        var values = new Dictionary<string, FormValue>
        {
            ["a"] = FormValue.FromBoolean(true)
        };

        var result = EvaluateExpression("""
            {
                "kind": "and",
                "expressions": [
                    { "kind": "isSet", "variableId": "a" },
                    { "kind": "isSet", "variableId": "b" }
                ]
            }
            """, values);

        Assert.False(result);
    }

    [Fact]
    public void EvaluateExpression_And_EmptyArray_ReturnsTrue()
    {
        var result = EvaluateExpression("""{ "kind": "and", "expressions": [] }""");

        Assert.True(result);
    }

    [Fact]
    public void EvaluateExpression_And_MissingExpressions_ReturnsFalse()
    {
        var result = EvaluateExpression("""{ "kind": "and" }""");

        Assert.False(result);
    }

    [Fact]
    public void EvaluateExpression_Or_OneTrue_ReturnsTrue()
    {
        var values = new Dictionary<string, FormValue>
        {
            ["a"] = FormValue.FromBoolean(true)
        };

        var result = EvaluateExpression("""
            {
                "kind": "or",
                "expressions": [
                    { "kind": "isSet", "variableId": "a" },
                    { "kind": "isSet", "variableId": "b" }
                ]
            }
            """, values);

        Assert.True(result);
    }

    [Fact]
    public void EvaluateExpression_Or_AllFalse_ReturnsFalse()
    {
        var result = EvaluateExpression("""
            {
                "kind": "or",
                "expressions": [
                    { "kind": "isSet", "variableId": "a" },
                    { "kind": "isSet", "variableId": "b" }
                ]
            }
            """);

        Assert.False(result);
    }

    [Fact]
    public void EvaluateExpression_Or_EmptyArray_ReturnsFalse()
    {
        var result = EvaluateExpression("""{ "kind": "or", "expressions": [] }""");

        Assert.False(result);
    }

    [Fact]
    public void EvaluateExpression_NestedAndOr_EvaluatesCorrectly()
    {
        var values = new Dictionary<string, FormValue>
        {
            ["a"] = FormValue.FromBoolean(true),
            ["c"] = FormValue.FromBoolean(true)
        };

        // (isSet(a) UND isSet(b)) ODER isSet(c) ergibt wahr, weil c gesetzt ist.
        var result = EvaluateExpression("""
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
            """, values);

        Assert.True(result);
    }
}
