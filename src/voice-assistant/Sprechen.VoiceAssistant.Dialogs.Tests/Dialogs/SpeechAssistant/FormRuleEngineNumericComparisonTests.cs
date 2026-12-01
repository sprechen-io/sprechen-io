using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormRuleEngineTestFixture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormRuleTestExpression;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormRuleEngineTestCollection.Name)]
public sealed class FormRuleEngineNumericComparisonTests
{
    [Fact]
    public void EvaluateExpression_Compare_GreaterThan_ReturnsTrue()
    {
        var result = EvaluateExpression(
            Compare("gt", Variable("age"), Constant(18)),
            new() { ["age"] = FormValue.FromInteger(42) });

        Assert.True(result);
    }

    [Fact]
    public void EvaluateExpression_Compare_LessThan_ReturnsFalse()
    {
        var result = EvaluateExpression(
            Compare("lt", Variable("age"), Constant(18)),
            new() { ["age"] = FormValue.FromInteger(42) });

        Assert.False(result);
    }

    [Fact]
    public void EvaluateExpression_Compare_EqualWithGte_ReturnsTrue()
    {
        var result = EvaluateExpression(
            Compare("gte", Variable("age"), Constant(42)),
            new() { ["age"] = FormValue.FromInteger(42) });

        Assert.True(result);
    }

    [Fact]
    public void EvaluateExpression_Compare_NonIntegerOperand_ReturnsFalse()
    {
        var result = EvaluateExpression(
            Compare("eq", Variable("name"), Constant("Max")),
            new() { ["name"] = FormValue.FromString("Max") });

        Assert.False(result);
    }
}
