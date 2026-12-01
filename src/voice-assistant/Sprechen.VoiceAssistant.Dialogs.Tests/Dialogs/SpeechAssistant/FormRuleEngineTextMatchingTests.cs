using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormRuleEngineTestFixture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormRuleTestExpression;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormRuleEngineTestCollection.Name)]
public sealed class FormRuleEngineTextMatchingTests
{
    [Fact]
    public void EvaluateExpression_Contains_SubstringPresent_ReturnsTrue()
    {
        var result = EvaluateExpression(
            Contains(Variable("text"), Constant("must")),
            new() { ["text"] = FormValue.FromString("Max Mustermann") });

        Assert.True(result);
    }

    [Fact]
    public void EvaluateExpression_Contains_SubstringAbsent_ReturnsFalse()
    {
        var result = EvaluateExpression(
            Contains(Variable("text"), Constant("anna")),
            new() { ["text"] = FormValue.FromString("Max Mustermann") });

        Assert.False(result);
    }

    [Fact]
    public void EvaluateExpression_Contains_EmptySubstring_ReturnsTrue()
    {
        var result = EvaluateExpression(
            Contains(Variable("text"), Constant("")),
            new() { ["text"] = FormValue.FromString("Max Mustermann") });

        Assert.True(result);
    }

    [Fact]
    public void EvaluateExpression_StartsWith_PrefixMatch_ReturnsTrue()
    {
        var result = EvaluateExpression(
            StartsWith(Variable("text"), Constant("max")),
            new() { ["text"] = FormValue.FromString("Max Mustermann") });

        Assert.True(result);
    }

    [Fact]
    public void EvaluateExpression_StartsWith_NoMatch_ReturnsFalse()
    {
        var result = EvaluateExpression(
            StartsWith(Variable("text"), Constant("anna")),
            new() { ["text"] = FormValue.FromString("Max Mustermann") });

        Assert.False(result);
    }
}
