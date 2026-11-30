using Sprechen.Mda.Contracts.V1.FormContracts;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormRuleEngineTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormRuleEngineTestCollection.Name)]
public sealed class FormRuleEngineVariableEmptinessTests
{
    [Fact]
    public void EvaluateExpression_IsEmpty_MissingVariable_ReturnsTrue()
    {
        Assert.True(EvaluateVariableCondition(ExpressionKinds.IsEmpty, "name"));
    }

    [Fact]
    public void EvaluateExpression_IsEmpty_EmptyString_ReturnsTrue()
    {
        Assert.True(EvaluateVariableCondition(ExpressionKinds.IsEmpty, "name", FormValue.FromString(string.Empty)));
    }

    [Fact]
    public void EvaluateExpression_IsEmpty_NonEmptyValue_ReturnsFalse()
    {
        Assert.False(EvaluateVariableCondition(ExpressionKinds.IsEmpty, "name", FormValue.FromString("Max")));
    }

    [Fact]
    public void EvaluateExpression_IsNotEmpty_NonEmptyValue_ReturnsTrue()
    {
        Assert.True(EvaluateVariableCondition(ExpressionKinds.IsNotEmpty, "name", FormValue.FromString("Max")));
    }

    [Fact]
    public void EvaluateExpression_IsNotEmpty_MissingVariable_ReturnsFalse()
    {
        Assert.False(EvaluateVariableCondition(ExpressionKinds.IsNotEmpty, "name"));
    }
}
