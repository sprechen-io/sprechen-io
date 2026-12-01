using System.Text.Json;
using Sprechen.Mda.Contracts.V1.FormContracts;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class FormRuleTestExpression
{
    internal static JsonElement Variable(string variableId)
        => JsonSerializer.SerializeToElement(new { kind = ValueExpressionKinds.Var, variableId });

    internal static JsonElement Constant<T>(T value)
        => JsonSerializer.SerializeToElement(new { kind = ValueExpressionKinds.Const, value });

    internal static JsonElement Equal(JsonElement left, JsonElement right)
        => Binary(ExpressionKinds.Equals, left, right);

    internal static JsonElement NotEqual(JsonElement left, JsonElement right)
        => Binary(ExpressionKinds.NotEquals, left, right);

    internal static JsonElement Compare(string comparisonOperator, JsonElement left, JsonElement right)
        => JsonSerializer.SerializeToElement(new { kind = ExpressionKinds.Compare, @operator = comparisonOperator, left, right });

    internal static JsonElement In(JsonElement value, params JsonElement[] set)
        => JsonSerializer.SerializeToElement(new { kind = ExpressionKinds.In, value, set });

    internal static JsonElement Contains(JsonElement text, JsonElement substring)
        => JsonSerializer.SerializeToElement(new { kind = ExpressionKinds.Contains, text, substring });

    internal static JsonElement StartsWith(JsonElement text, JsonElement prefix)
        => JsonSerializer.SerializeToElement(new { kind = ExpressionKinds.StartsWith, text, prefix });

    internal static JsonElement And(params JsonElement[] expressions)
        => JsonSerializer.SerializeToElement(new { kind = ExpressionKinds.And, expressions });

    internal static JsonElement Or(params JsonElement[] expressions)
        => JsonSerializer.SerializeToElement(new { kind = ExpressionKinds.Or, expressions });

    internal static JsonElement Not(JsonElement expression)
        => JsonSerializer.SerializeToElement(new { kind = ExpressionKinds.Not, expression });

    internal static JsonElement IsSet(string variableId)
        => JsonSerializer.SerializeToElement(new { kind = ExpressionKinds.IsSet, variableId });

    private static JsonElement Binary(string kind, JsonElement left, JsonElement right)
        => JsonSerializer.SerializeToElement(new { kind, left, right });
}
