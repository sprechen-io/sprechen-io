using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormRuleEngineTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormRuleEngineTestCollection.Name)]
public sealed class FormRuleEngineValueExpressionTests
{
    [Fact]
    public void TryEvaluateValueExpression_Var_ReturnsValue()
    {
        var values = new Dictionary<string, FormValue>
        {
            ["name"] = FormValue.FromString("Max")
        };
        var engine = CreateEngine(values);

        var expression = ParseJson("""{ "kind": "var", "variableId": "name" }""");

        var result = engine.TryEvaluateValueExpression(expression, out var value);

        Assert.True(result);
        Assert.NotNull(value);
        Assert.Equal("Max", value.Value.String);
    }

    [Fact]
    public void TryEvaluateValueExpression_Var_MissingVariable_ReturnsNullValue()
    {
        var engine = CreateEngine();

        var expression = ParseJson("""{ "kind": "var", "variableId": "missing" }""");

        var result = engine.TryEvaluateValueExpression(expression, out var value);

        Assert.True(result);
        Assert.Null(value);
    }

    [Fact]
    public void TryEvaluateValueExpression_ConstString_ReturnsValue()
    {
        var engine = CreateEngine();

        var expression = ParseJson("""{ "kind": "const", "value": "hello" }""");

        var result = engine.TryEvaluateValueExpression(expression, out var value);

        Assert.True(result);
        Assert.NotNull(value);
        Assert.Equal("hello", value.Value.String);
    }

    [Fact]
    public void TryEvaluateValueExpression_ConstInteger_ReturnsValue()
    {
        var engine = CreateEngine();

        var expression = ParseJson("""{ "kind": "const", "value": 42 }""");

        var result = engine.TryEvaluateValueExpression(expression, out var value);

        Assert.True(result);
        Assert.NotNull(value);
        Assert.Equal(42, value.Value.Integer);
    }

    [Fact]
    public void TryEvaluateValueExpression_ConstBoolean_ReturnsValue()
    {
        var engine = CreateEngine();

        var expression = ParseJson("""{ "kind": "const", "value": true }""");

        var result = engine.TryEvaluateValueExpression(expression, out var value);

        Assert.True(result);
        Assert.NotNull(value);
        Assert.True(value.Value.Boolean);
    }

    [Fact]
    public void TryEvaluateValueExpression_UnknownKind_ReturnsFalse()
    {
        var engine = CreateEngine();

        var expression = ParseJson("""{ "kind": "unknown", "value": "test" }""");

        var result = engine.TryEvaluateValueExpression(expression, out _);

        Assert.False(result);
    }

    [Fact]
    public void TryEvaluateValueExpression_MissingKind_ReturnsFalse()
    {
        var engine = CreateEngine();

        var expression = ParseJson("""{ "value": "test" }""");

        var result = engine.TryEvaluateValueExpression(expression, out _);

        Assert.False(result);
    }
}
