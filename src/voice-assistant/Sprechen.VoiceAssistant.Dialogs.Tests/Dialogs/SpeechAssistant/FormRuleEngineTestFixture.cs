using System.Text.Json;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class FormRuleEngineTestFixture
{
    internal static JsonElement ParseJson(string json)
    {
        return JsonDocument.Parse(json).RootElement;
    }

    internal static FormRuleEngine CreateEngine(Dictionary<string, FormValue>? values = null)
    {
        values ??= [];
        return new FormRuleEngine(variableId =>
            values.TryGetValue(variableId, out var value) ? value : null);
    }

    internal static bool EvaluateExpression(string json, Dictionary<string, FormValue>? values = null)
        => EvaluateExpression(ParseJson(json), values);

    internal static bool EvaluateExpression(JsonElement expression, Dictionary<string, FormValue>? values = null)
        => CreateEngine(values).EvaluateExpression(expression);

    internal static bool EvaluateVariableCondition(string kind, string? variableId, FormValue? value = null)
    {
        Dictionary<string, FormValue>? values = null;
        if (variableId is not null && value is { } storedValue)
        {
            values = new Dictionary<string, FormValue> { [variableId] = storedValue };
        }

        var expression = variableId is null
            ? JsonSerializer.SerializeToElement(new { kind })
            : JsonSerializer.SerializeToElement(new { kind, variableId });

        return CreateEngine(values).EvaluateExpression(expression);
    }
}
