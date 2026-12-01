using Sprechen.Mda.Contracts.V1.FormContracts;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormRuleEngineTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormRuleEngineTestCollection.Name)]
public sealed class FormRuleEngineVariablePresenceTests
{
    [Fact]
    public void EvaluateExpression_IsSet_VariableExists_ReturnsTrue()
    {
        Assert.True(EvaluateVariableCondition(ExpressionKinds.IsSet, "name", FormValue.FromString("Max")));
    }

    [Fact]
    public void EvaluateExpression_IsSet_VariableMissing_ReturnsFalse()
    {
        Assert.False(EvaluateVariableCondition(ExpressionKinds.IsSet, "name"));
    }

    [Fact]
    public void EvaluateExpression_IsSet_MissingVariableId_ReturnsFalse()
    {
        Assert.False(EvaluateVariableCondition(ExpressionKinds.IsSet, variableId: null));
    }

    [Fact]
    public void EvaluateExpression_IsSet_EmptyVariableId_ReturnsFalse()
    {
        Assert.False(EvaluateVariableCondition(ExpressionKinds.IsSet, ""));
    }

    [Fact]
    public void EvaluateExpression_IsNotSet_VariableMissing_ReturnsTrue()
    {
        Assert.True(EvaluateVariableCondition(ExpressionKinds.IsNotSet, "name"));
    }

    [Fact]
    public void EvaluateExpression_IsNotSet_VariableExists_ReturnsFalse()
    {
        Assert.False(EvaluateVariableCondition(ExpressionKinds.IsNotSet, "name", FormValue.FromString("Max")));
    }

    [Fact]
    public void EvaluateExpression_IsNotSet_EmptyVariableId_ReturnsTrue()
    {
        Assert.True(EvaluateVariableCondition(ExpressionKinds.IsNotSet, ""));
    }
}
