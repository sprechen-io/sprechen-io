using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormRuleEngineTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormRuleEngineTestCollection.Name)]
public sealed class FormRuleEngineInequalityTests
{
    [Fact]
    public void EvaluateExpression_NotEquals_SameValues_ReturnsFalse()
    {
        var result = EvaluateExpression("""
            {
                "kind": "notEquals",
                "left": { "kind": "var", "variableId": "name" },
                "right": { "kind": "const", "value": "Max" }
            }
            """, new() { ["name"] = FormValue.FromString("Max") });

        Assert.False(result);
    }

    [Fact]
    public void EvaluateExpression_NotEquals_DifferentValues_ReturnsTrue()
    {
        var result = EvaluateExpression("""
            {
                "kind": "notEquals",
                "left": { "kind": "var", "variableId": "name" },
                "right": { "kind": "const", "value": "Anna" }
            }
            """, new() { ["name"] = FormValue.FromString("Max") });

        Assert.True(result);
    }

    [Fact]
    public void EvaluateExpression_NotEquals_MissingVariable_ReturnsFalse()
    {
        var result = EvaluateExpression("""
            {
                "kind": "notEquals",
                "left": { "kind": "var", "variableId": "missing" },
                "right": { "kind": "const", "value": "Anna" }
            }
            """);

        Assert.False(result);
    }
}
