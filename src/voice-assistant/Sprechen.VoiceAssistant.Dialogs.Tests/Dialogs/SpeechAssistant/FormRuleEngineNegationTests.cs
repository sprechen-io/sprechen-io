using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormRuleEngineTestFixture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormRuleTestExpression;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormRuleEngineTestCollection.Name)]
public sealed class FormRuleEngineNegationTests
{
    [Fact]
    public void EvaluateExpression_Not_InvertsTrue()
    {
        var result = EvaluateExpression(
            Not(IsSet("a")),
            new() { ["a"] = FormValue.FromBoolean(true) });

        Assert.False(result);
    }

    [Fact]
    public void EvaluateExpression_Not_InvertsFalse()
    {
        var result = EvaluateExpression(Not(IsSet("a")));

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
        var result = EvaluateExpression(
            Not(Equal(Variable("status"), Constant("inactive"))),
            new() { ["status"] = FormValue.FromString("active") });

        Assert.True(result);
    }

    [Fact]
    public void EvaluateExpression_DeeplyNested_EvaluatesCorrectly()
    {
        // NOT (NOT (x == 5)) = NOT (NOT true) = NOT false = true
        var result = EvaluateExpression(
            Not(Not(Equal(Variable("x"), Constant(5)))),
            new() { ["x"] = FormValue.FromInteger(5) });

        Assert.True(result);
    }
}
