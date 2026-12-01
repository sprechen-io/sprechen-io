using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormRuleEngineTestFixture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormRuleTestExpression;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormRuleEngineTestCollection.Name)]
public sealed class FormRuleEngineInequalityTests
{
    [Fact]
    public void EvaluateExpression_NotEquals_SameValues_ReturnsFalse()
    {
        var result = EvaluateExpression(
            NotEqual(Variable("name"), Constant("Max")),
            new() { ["name"] = FormValue.FromString("Max") });

        Assert.False(result);
    }

    [Fact]
    public void EvaluateExpression_NotEquals_DifferentValues_ReturnsTrue()
    {
        var result = EvaluateExpression(
            NotEqual(Variable("name"), Constant("Anna")),
            new() { ["name"] = FormValue.FromString("Max") });

        Assert.True(result);
    }

    [Fact]
    public void EvaluateExpression_NotEquals_MissingVariable_ReturnsFalse()
    {
        var result = EvaluateExpression(NotEqual(Variable("missing"), Constant("Anna")));

        Assert.False(result);
    }
}
