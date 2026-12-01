using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormRuleEngineTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormRuleEngineTestCollection.Name)]
public sealed class FormRuleEngineInputTests
{
    [Fact]
    public void EvaluateExpression_NotAnObject_ReturnsFalse()
    {
        var engine = CreateEngine();
        var expression = ParseJson("\"not an object\"");

        Assert.False(engine.EvaluateExpression(expression));
    }

    [Fact]
    public void EvaluateExpression_MissingKind_ReturnsFalse()
    {
        var engine = CreateEngine();
        var expression = ParseJson("""{ "variableId": "x" }""");

        Assert.False(engine.EvaluateExpression(expression));
    }

    [Fact]
    public void EvaluateExpression_UnknownKind_ThrowsInvalidOperationException()
    {
        var engine = CreateEngine();
        var expression = ParseJson("""{ "kind": "unknownKind" }""");

        Assert.Throws<InvalidOperationException>(() => engine.EvaluateExpression(expression));
    }

    [Fact]
    public void EvaluateExpression_CustomKind_ThrowsInvalidOperationException()
    {
        var engine = CreateEngine();
        var expression = ParseJson("""
            {
                "kind": "custom",
                "customName": "myExpression",
                "payload": {}
            }
            """);

        Assert.Throws<InvalidOperationException>(() => engine.EvaluateExpression(expression));
    }

    [Fact]
    public void EvaluateExpression_EmptyKind_ReturnsFalse()
    {
        var engine = CreateEngine();
        var expression = ParseJson("""{ "kind": "" }""");

        Assert.False(engine.EvaluateExpression(expression));
    }

    [Fact]
    public void EvaluateExpression_WhitespaceKind_ReturnsFalse()
    {
        var engine = CreateEngine();
        var expression = ParseJson("""{ "kind": "   " }""");

        Assert.False(engine.EvaluateExpression(expression));
    }

    [Fact]
    public void EvaluateExpression_KindIsCaseInsensitive()
    {
        var values = new Dictionary<string, FormValue>
        {
            ["x"] = FormValue.FromBoolean(true)
        };
        var engine = CreateEngine(values);

        var expression = ParseJson("""{ "kind": "ISSET", "variableId": "x" }""");

        Assert.True(engine.EvaluateExpression(expression));
    }

    [Fact]
    public void Constructor_ThrowsOnNullGetVariableValue()
    {
        Assert.Throws<ArgumentNullException>(() => new FormRuleEngine(null!));
    }
}
