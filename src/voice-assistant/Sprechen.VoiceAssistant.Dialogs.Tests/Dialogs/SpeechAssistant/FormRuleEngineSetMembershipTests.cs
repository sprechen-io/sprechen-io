using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormRuleEngineTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormRuleEngineTestCollection.Name)]
public sealed class FormRuleEngineSetMembershipTests
{
    [Fact]
    public void EvaluateExpression_In_ValueInSet_ReturnsTrue()
    {
        var values = new Dictionary<string, FormValue>
        {
            ["country"] = FormValue.FromString("DE")
        };
        var engine = CreateEngine(values);

        var expression = ParseJson("""
            {
                "kind": "in",
                "value": { "kind": "var", "variableId": "country" },
                "set": [
                    { "kind": "const", "value": "AT" },
                    { "kind": "const", "value": "DE" },
                    { "kind": "const", "value": "CH" }
                ]
            }
            """);

        Assert.True(engine.EvaluateExpression(expression));
    }

    [Fact]
    public void EvaluateExpression_In_ValueNotInSet_ReturnsFalse()
    {
        var values = new Dictionary<string, FormValue>
        {
            ["country"] = FormValue.FromString("FR")
        };
        var engine = CreateEngine(values);

        var expression = ParseJson("""
            {
                "kind": "in",
                "value": { "kind": "var", "variableId": "country" },
                "set": [
                    { "kind": "const", "value": "AT" },
                    { "kind": "const", "value": "DE" },
                    { "kind": "const", "value": "CH" }
                ]
            }
            """);

        Assert.False(engine.EvaluateExpression(expression));
    }

    [Fact]
    public void EvaluateExpression_In_EmptySet_ReturnsFalse()
    {
        var values = new Dictionary<string, FormValue>
        {
            ["country"] = FormValue.FromString("DE")
        };
        var engine = CreateEngine(values);

        var expression = ParseJson("""
            {
                "kind": "in",
                "value": { "kind": "var", "variableId": "country" },
                "set": []
            }
            """);

        Assert.False(engine.EvaluateExpression(expression));
    }
}
