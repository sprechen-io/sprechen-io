using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormRuleEngineTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormRuleEngineTestCollection.Name)]
public sealed class FormRuleEngineInequalityTests
{
    [Fact]
    public void EvaluateExpression_NotEquals_SameValues_ReturnsFalse()
    {
        var values = new Dictionary<string, FormValue>
        {
            ["name"] = FormValue.FromString("Max")
        };
        var engine = CreateEngine(values);

        var expression = ParseJson("""
            {
                "kind": "notEquals",
                "left": { "kind": "var", "variableId": "name" },
                "right": { "kind": "const", "value": "Max" }
            }
            """);

        Assert.False(engine.EvaluateExpression(expression));
    }

    [Fact]
    public void EvaluateExpression_NotEquals_DifferentValues_ReturnsTrue()
    {
        var values = new Dictionary<string, FormValue>
        {
            ["name"] = FormValue.FromString("Max")
        };
        var engine = CreateEngine(values);

        var expression = ParseJson("""
            {
                "kind": "notEquals",
                "left": { "kind": "var", "variableId": "name" },
                "right": { "kind": "const", "value": "Anna" }
            }
            """);

        Assert.True(engine.EvaluateExpression(expression));
    }

    [Fact]
    public void EvaluateExpression_NotEquals_MissingVariable_ReturnsFalse()
    {
        var engine = CreateEngine();

        var expression = ParseJson("""
            {
                "kind": "notEquals",
                "left": { "kind": "var", "variableId": "missing" },
                "right": { "kind": "const", "value": "Anna" }
            }
            """);

        Assert.False(engine.EvaluateExpression(expression));
    }
}
