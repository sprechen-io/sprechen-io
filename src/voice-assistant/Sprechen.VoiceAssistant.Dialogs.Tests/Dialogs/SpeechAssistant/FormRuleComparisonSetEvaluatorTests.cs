using System.Collections.Immutable;
using Sprechen.VoiceAssistant.FormEngine.Dialogs.SpeechAssistant;
using Sprechen.VoiceAssistant.InputParsing.Dialogs.SpeechAssistant;
using Xunit;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormRuleTestExpression;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

/// <summary>
/// Prüft Gleichheit und Ungleichheit vollständiger Mengen unabhängig von der Reihenfolge.
/// Bei in genügt für einen Mengenwert ein passendes Element. Weitere Beispiele
/// prüfen skalare Werte.
/// </summary>
public sealed class FormRuleComparisonSetEvaluatorTests
{
    private static FormRuleComparisonExpressionEvaluator CreateEvaluator(IReadOnlyDictionary<string, FormValue> variables)
        => new(new FormRuleValueExpressionEvaluator(id => variables.TryGetValue(id, out var value) ? value : null));

    private static readonly IReadOnlyDictionary<string, FormValue> Vars = new Dictionary<string, FormValue>
    {
        ["channels"] = FormValue.FromSet(ImmutableArray.Create("phone", "email")),
        ["color"] = FormValue.FromString("gruen")
    };

    [Fact]
    public void RuleEquals_SetVarEqualsConstSet_DifferentOrder_Passes()
    {
        var evaluator = CreateEvaluator(Vars);
        var expression = Equal(Variable("channels"), Constant(new[] { "email", "phone" }));
        Assert.True(evaluator.EvaluateEquals(expression));
    }

    [Fact]
    public void RuleEquals_SetVarSubsetOfConst_Fails()
    {
        var evaluator = CreateEvaluator(new Dictionary<string, FormValue>
        {
            ["channels"] = FormValue.FromSet(ImmutableArray.Create("phone"))
        });
        var expression = Equal(Variable("channels"), Constant(new[] { "email", "phone" }));
        Assert.False(evaluator.EvaluateEquals(expression));
    }

    [Fact]
    public void RuleNotEquals_DifferentSet_Passes()
    {
        var evaluator = CreateEvaluator(new Dictionary<string, FormValue>
        {
            ["channels"] = FormValue.FromSet(ImmutableArray.Create("letter"))
        });
        var expression = NotEqual(Variable("channels"), Constant(new[] { "email" }));
        Assert.True(evaluator.EvaluateNotEquals(expression));
    }

    [Fact]
    public void RuleIn_ScalarCandidateInList_Passes()
    {
        var evaluator = CreateEvaluator(Vars);
        var expression = In(Variable("color"), Constant("gruen"), Constant("rot"));
        Assert.True(evaluator.EvaluateIn(expression));
    }

    [Fact]
    public void RuleIn_SetCandidateAnyElementMatches_Passes()
    {
        // channels enthält phone und email; das gemeinsame Element email genügt für in.
        var evaluator = CreateEvaluator(Vars);
        var expression = In(Variable("channels"), Constant("email"), Constant("letter"));
        Assert.True(evaluator.EvaluateIn(expression));
    }

    [Fact]
    public void RuleIn_SetCandidateNoElementMatches_Fails()
    {
        var evaluator = CreateEvaluator(Vars);
        var expression = In(Variable("channels"), Constant("letter"), Constant("fax"));
        Assert.False(evaluator.EvaluateIn(expression));
    }

    [Fact]
    public void RuleEquals_ScalarVarEqualsConst_Passes()
    {
        var evaluator = CreateEvaluator(Vars);
        var expression = Equal(Variable("color"), Constant("gruen"));
        Assert.True(evaluator.EvaluateEquals(expression));
    }
}
