using System.Text.Json;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class FormContractTestValues
{
    internal static VariableDefinition CreateStringVariable(string variableId, string? formatHint = null)
    {
        return new VariableDefinition
        {
            VariableId = VariableId.From(variableId),
            Name = variableId,
            ValueType = formatHint is null
                ? CreateValueType("string")
                : CreateStringValueTypeWithFormatHint(formatHint)
        };
    }

    internal static JsonElement CreateValueType(string kind)
    {
        using var doc = JsonDocument.Parse($"{{\"kind\":\"{kind}\"}}");
        return doc.RootElement.Clone();
    }

    private static JsonElement CreateStringValueTypeWithFormatHint(string formatHint)
    {
        using var doc = JsonDocument.Parse($$"""{"kind":"string","formatHint":"{{formatHint}}"}""");
        return doc.RootElement.Clone();
    }
}
