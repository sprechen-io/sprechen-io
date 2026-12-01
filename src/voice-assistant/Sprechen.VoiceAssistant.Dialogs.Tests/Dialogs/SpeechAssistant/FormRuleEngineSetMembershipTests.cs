using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormRuleEngineTestFixture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormRuleTestExpression;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormRuleEngineTestCollection.Name)]
public sealed class FormRuleEngineSetMembershipTests
{
    [Fact]
    public void EvaluateExpression_In_ValueInSet_ReturnsTrue()
    {
        var result = EvaluateExpression(
            In(Variable("country"), Constant("AT"), Constant("DE"), Constant("CH")),
            new() { ["country"] = FormValue.FromString("DE") });

        Assert.True(result);
    }

    [Fact]
    public void EvaluateExpression_In_ValueNotInSet_ReturnsFalse()
    {
        var result = EvaluateExpression(
            In(Variable("country"), Constant("AT"), Constant("DE"), Constant("CH")),
            new() { ["country"] = FormValue.FromString("FR") });

        Assert.False(result);
    }

    [Fact]
    public void EvaluateExpression_In_EmptySet_ReturnsFalse()
    {
        var result = EvaluateExpression(
            In(Variable("country")),
            new() { ["country"] = FormValue.FromString("DE") });

        Assert.False(result);
    }
}
