using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormRuleEngineTestFixture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormRuleTestExpression;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormRuleEngineTestCollection.Name)]
public sealed class FormRuleEngineValueExpressionTests
{
    [Fact]
    public void TryEvaluateValueExpression_Var_ReturnsValue()
    {
        var engine = CreateEngine(new() { ["name"] = FormValue.FromString("Max") });

        var result = engine.TryEvaluateValueExpression(Variable("name"), out var value);

        Assert.True(result);
        Assert.NotNull(value);
        Assert.Equal("Max", value.Value.String);
    }

    [Fact]
    public void TryEvaluateValueExpression_Var_MissingVariable_ReturnsNullValue()
    {
        var result = CreateEngine().TryEvaluateValueExpression(Variable("missing"), out var value);

        Assert.True(result);
        Assert.Null(value);
    }

    [Fact]
    public void TryEvaluateValueExpression_ConstString_ReturnsValue()
    {
        var result = CreateEngine().TryEvaluateValueExpression(Constant("hello"), out var value);

        Assert.True(result);
        Assert.NotNull(value);
        Assert.Equal("hello", value.Value.String);
    }

    [Fact]
    public void TryEvaluateValueExpression_ConstInteger_ReturnsValue()
    {
        var result = CreateEngine().TryEvaluateValueExpression(Constant(42), out var value);

        Assert.True(result);
        Assert.NotNull(value);
        Assert.Equal(42, value.Value.Integer);
    }

    [Fact]
    public void TryEvaluateValueExpression_ConstBoolean_ReturnsValue()
    {
        var result = CreateEngine().TryEvaluateValueExpression(Constant(true), out var value);

        Assert.True(result);
        Assert.NotNull(value);
        Assert.True(value.Value.Boolean);
    }

    [Fact]
    public void TryEvaluateValueExpression_UnknownKind_ReturnsFalse()
    {
        var result = CreateEngine().TryEvaluateValueExpression(
            ParseJson("""{ "kind": "unknown", "value": "test" }"""), out _);

        Assert.False(result);
    }

    [Fact]
    public void TryEvaluateValueExpression_MissingKind_ReturnsFalse()
    {
        var result = CreateEngine().TryEvaluateValueExpression(ParseJson("""{ "value": "test" }"""), out _);

        Assert.False(result);
    }
}
