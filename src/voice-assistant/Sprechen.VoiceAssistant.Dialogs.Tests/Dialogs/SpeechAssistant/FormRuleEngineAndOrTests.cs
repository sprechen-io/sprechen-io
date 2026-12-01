using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormRuleEngineTestFixture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormRuleTestExpression;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormRuleEngineTestCollection.Name)]
public sealed class FormRuleEngineAndOrTests
{
    [Fact]
    public void EvaluateExpression_And_AllTrue_ReturnsTrue()
    {
        var result = EvaluateExpression(And(IsSet("a"), IsSet("b")), new()
        {
            ["a"] = FormValue.FromBoolean(true),
            ["b"] = FormValue.FromBoolean(true)
        });

        Assert.True(result);
    }

    [Fact]
    public void EvaluateExpression_And_OneFalse_ReturnsFalse()
    {
        var result = EvaluateExpression(
            And(IsSet("a"), IsSet("b")),
            new() { ["a"] = FormValue.FromBoolean(true) });

        Assert.False(result);
    }

    [Fact]
    public void EvaluateExpression_And_EmptyArray_ReturnsTrue()
    {
        var result = EvaluateExpression(And());

        Assert.True(result);
    }

    [Fact]
    public void EvaluateExpression_And_MissingExpressions_ReturnsFalse()
    {
        var result = EvaluateExpression("""{ "kind": "and" }""");

        Assert.False(result);
    }

    [Fact]
    public void EvaluateExpression_Or_OneTrue_ReturnsTrue()
    {
        var result = EvaluateExpression(
            Or(IsSet("a"), IsSet("b")),
            new() { ["a"] = FormValue.FromBoolean(true) });

        Assert.True(result);
    }

    [Fact]
    public void EvaluateExpression_Or_AllFalse_ReturnsFalse()
    {
        var result = EvaluateExpression(Or(IsSet("a"), IsSet("b")));

        Assert.False(result);
    }

    [Fact]
    public void EvaluateExpression_Or_EmptyArray_ReturnsFalse()
    {
        var result = EvaluateExpression(Or());

        Assert.False(result);
    }

    [Fact]
    public void EvaluateExpression_NestedAndOr_EvaluatesCorrectly()
    {
        // (isSet(a) UND isSet(b)) ODER isSet(c) ergibt wahr, weil c gesetzt ist.
        var result = EvaluateExpression(Or(And(IsSet("a"), IsSet("b")), IsSet("c")), new()
        {
            ["a"] = FormValue.FromBoolean(true),
            ["c"] = FormValue.FromBoolean(true)
        });

        Assert.True(result);
    }
}
