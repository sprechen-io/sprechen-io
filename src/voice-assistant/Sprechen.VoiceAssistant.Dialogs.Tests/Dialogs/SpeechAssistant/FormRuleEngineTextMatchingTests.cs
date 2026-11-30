using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormRuleEngineTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormRuleEngineTestCollection.Name)]
public sealed class FormRuleEngineTextMatchingTests
{
    [Fact]
    public void EvaluateExpression_Contains_SubstringPresent_ReturnsTrue()
    {
        var values = new Dictionary<string, FormValue>
        {
            ["text"] = FormValue.FromString("Max Mustermann")
        };
        var engine = CreateEngine(values);

        var expression = ParseJson("""
            {
                "kind": "contains",
                "text": { "kind": "var", "variableId": "text" },
                "substring": { "kind": "const", "value": "must" }
            }
            """);

        Assert.True(engine.EvaluateExpression(expression));
    }

    [Fact]
    public void EvaluateExpression_Contains_SubstringAbsent_ReturnsFalse()
    {
        var values = new Dictionary<string, FormValue>
        {
            ["text"] = FormValue.FromString("Max Mustermann")
        };
        var engine = CreateEngine(values);

        var expression = ParseJson("""
            {
                "kind": "contains",
                "text": { "kind": "var", "variableId": "text" },
                "substring": { "kind": "const", "value": "anna" }
            }
            """);

        Assert.False(engine.EvaluateExpression(expression));
    }

    [Fact]
    public void EvaluateExpression_Contains_EmptySubstring_ReturnsTrue()
    {
        var values = new Dictionary<string, FormValue>
        {
            ["text"] = FormValue.FromString("Max Mustermann")
        };
        var engine = CreateEngine(values);

        var expression = ParseJson("""
            {
                "kind": "contains",
                "text": { "kind": "var", "variableId": "text" },
                "substring": { "kind": "const", "value": "" }
            }
            """);

        Assert.True(engine.EvaluateExpression(expression));
    }

    [Fact]
    public void EvaluateExpression_StartsWith_PrefixMatch_ReturnsTrue()
    {
        var values = new Dictionary<string, FormValue>
        {
            ["text"] = FormValue.FromString("Max Mustermann")
        };
        var engine = CreateEngine(values);

        var expression = ParseJson("""
            {
                "kind": "startsWith",
                "text": { "kind": "var", "variableId": "text" },
                "prefix": { "kind": "const", "value": "max" }
            }
            """);

        Assert.True(engine.EvaluateExpression(expression));
    }

    [Fact]
    public void EvaluateExpression_StartsWith_NoMatch_ReturnsFalse()
    {
        var values = new Dictionary<string, FormValue>
        {
            ["text"] = FormValue.FromString("Max Mustermann")
        };
        var engine = CreateEngine(values);

        var expression = ParseJson("""
            {
                "kind": "startsWith",
                "text": { "kind": "var", "variableId": "text" },
                "prefix": { "kind": "const", "value": "anna" }
            }
            """);

        Assert.False(engine.EvaluateExpression(expression));
    }
}
