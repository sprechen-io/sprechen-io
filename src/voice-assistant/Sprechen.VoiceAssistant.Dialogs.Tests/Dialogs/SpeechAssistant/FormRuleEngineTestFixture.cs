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
}
