using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormRuleEngineTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormRuleEngineTestCollection.Name)]
public sealed class FormRuleEngineNegationTests
{
    private const string NotIsSetJson = """
        {
            "kind": "not",
            "expression": { "kind": "isSet", "variableId": "a" }
        }
        """;

    [Fact]
    public void EvaluateExpression_Not_InvertsTrue()
    {
        var result = EvaluateExpression(NotIsSetJson, new() { ["a"] = FormValue.FromBoolean(true) });

        Assert.False(result);
    }

    [Fact]
    public void EvaluateExpression_Not_InvertsFalse()
    {
        var result = EvaluateExpression(NotIsSetJson);

        Assert.True(result);
    }

    [Fact]
    public void EvaluateExpression_Not_MissingExpression_ReturnsFalse()
    {
        var result = EvaluateExpression("""{ "kind": "not" }""");

        Assert.False(result);
    }

    [Fact]
    public void EvaluateExpression_NotWithEquals_EvaluatesCorrectly()
    {
        // NOT (status == "inactive")
        var result = EvaluateExpression("""
            {
                "kind": "not",
                "expression": {
                    "kind": "equals",
                    "left": { "kind": "var", "variableId": "status" },
                    "right": { "kind": "const", "value": "inactive" }
                }
            }
            """, new() { ["status"] = FormValue.FromString("active") });

        Assert.True(result);
    }

    [Fact]
    public void EvaluateExpression_DeeplyNested_EvaluatesCorrectly()
    {
        // NOT (NOT (x == 5)) = NOT (NOT true) = NOT false = true
        var result = EvaluateExpression("""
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
            """, new() { ["x"] = FormValue.FromInteger(5) });

        Assert.True(result);
    }
}
