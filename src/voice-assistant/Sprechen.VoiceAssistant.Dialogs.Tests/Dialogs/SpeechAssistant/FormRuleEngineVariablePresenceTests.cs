using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormRuleEngineTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormRuleEngineTestCollection.Name)]
public sealed class FormRuleEngineVariablePresenceTests
{
    [Fact]
    public void EvaluateExpression_IsSet_VariableExists_ReturnsTrue()
    {
        var values = new Dictionary<string, FormValue>
        {
            ["name"] = FormValue.FromString("Max")
        };
        var engine = CreateEngine(values);

        var expression = ParseJson("""{ "kind": "isSet", "variableId": "name" }""");

        Assert.True(engine.EvaluateExpression(expression));
    }

    [Fact]
    public void EvaluateExpression_IsSet_VariableMissing_ReturnsFalse()
    {
        var engine = CreateEngine();

        var expression = ParseJson("""{ "kind": "isSet", "variableId": "name" }""");

        Assert.False(engine.EvaluateExpression(expression));
    }

    [Fact]
    public void EvaluateExpression_IsSet_MissingVariableId_ReturnsFalse()
    {
        var engine = CreateEngine();
        var expression = ParseJson("""{ "kind": "isSet" }""");

        Assert.False(engine.EvaluateExpression(expression));
    }

    [Fact]
    public void EvaluateExpression_IsSet_EmptyVariableId_ReturnsFalse()
    {
        var engine = CreateEngine();
        var expression = ParseJson("""{ "kind": "isSet", "variableId": "" }""");

        Assert.False(engine.EvaluateExpression(expression));
    }

    [Fact]
    public void EvaluateExpression_IsNotSet_VariableMissing_ReturnsTrue()
    {
        var engine = CreateEngine();

        var expression = ParseJson("""{ "kind": "isNotSet", "variableId": "name" }""");

        Assert.True(engine.EvaluateExpression(expression));
    }

    [Fact]
    public void EvaluateExpression_IsNotSet_VariableExists_ReturnsFalse()
    {
        var values = new Dictionary<string, FormValue>
        {
            ["name"] = FormValue.FromString("Max")
        };
        var engine = CreateEngine(values);

        var expression = ParseJson("""{ "kind": "isNotSet", "variableId": "name" }""");

        Assert.False(engine.EvaluateExpression(expression));
    }

    [Fact]
    public void EvaluateExpression_IsNotSet_EmptyVariableId_ReturnsTrue()
    {
        var engine = CreateEngine();
        var expression = ParseJson("""{ "kind": "isNotSet", "variableId": "" }""");

        Assert.True(engine.EvaluateExpression(expression));
    }
}
