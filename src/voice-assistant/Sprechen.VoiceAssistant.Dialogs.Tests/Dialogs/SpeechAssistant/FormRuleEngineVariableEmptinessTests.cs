using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormRuleEngineTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormRuleEngineTestCollection.Name)]
public sealed class FormRuleEngineVariableEmptinessTests
{
    [Fact]
    public void EvaluateExpression_IsEmpty_MissingVariable_ReturnsTrue()
    {
        var engine = CreateEngine();
        var expression = ParseJson("""{ "kind": "isEmpty", "variableId": "name" }""");

        Assert.True(engine.EvaluateExpression(expression));
    }

    [Fact]
    public void EvaluateExpression_IsEmpty_EmptyString_ReturnsTrue()
    {
        var values = new Dictionary<string, FormValue>
        {
            ["name"] = FormValue.FromString(string.Empty)
        };
        var engine = CreateEngine(values);
        var expression = ParseJson("""{ "kind": "isEmpty", "variableId": "name" }""");

        Assert.True(engine.EvaluateExpression(expression));
    }

    [Fact]
    public void EvaluateExpression_IsEmpty_NonEmptyValue_ReturnsFalse()
    {
        var values = new Dictionary<string, FormValue>
        {
            ["name"] = FormValue.FromString("Max")
        };
        var engine = CreateEngine(values);
        var expression = ParseJson("""{ "kind": "isEmpty", "variableId": "name" }""");

        Assert.False(engine.EvaluateExpression(expression));
    }

    [Fact]
    public void EvaluateExpression_IsNotEmpty_NonEmptyValue_ReturnsTrue()
    {
        var values = new Dictionary<string, FormValue>
        {
            ["name"] = FormValue.FromString("Max")
        };
        var engine = CreateEngine(values);
        var expression = ParseJson("""{ "kind": "isNotEmpty", "variableId": "name" }""");

        Assert.True(engine.EvaluateExpression(expression));
    }

    [Fact]
    public void EvaluateExpression_IsNotEmpty_MissingVariable_ReturnsFalse()
    {
        var engine = CreateEngine();
        var expression = ParseJson("""{ "kind": "isNotEmpty", "variableId": "name" }""");

        Assert.False(engine.EvaluateExpression(expression));
    }
}
