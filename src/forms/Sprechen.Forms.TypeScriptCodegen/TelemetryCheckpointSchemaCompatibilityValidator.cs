using System.Text.Json;

namespace Sprechen.Forms.TypeScriptCodegen;

internal static class TelemetryCheckpointSchemaCompatibilityValidator
{
    private static readonly HashSet<string> SupportedSchemaKeywords =
    [
        "$schema",
        "$id",
        "$defs",
        "$ref",
        "title",
        "description",
        "allOf",
        "anyOf",
        "oneOf",
        "not",
        "const",
        "enum",
        "type",
        "minLength",
        "maxLength",
        "pattern",
        "format",
        "minimum",
        "maximum",
        "minItems",
        "maxItems",
        "items",
        "required",
        "properties",
        "additionalProperties",
        "unevaluatedProperties",
        "if",
        "then",
        "else",
    ];

    internal static void EnsureOnlySupportedKeywords(JsonElement schema, string sourceName)
        => EnsureOnlySupportedKeywords(schema, sourceName, "#");

    private static void EnsureOnlySupportedKeywords(
        JsonElement schema,
        string sourceName,
        string pointer)
    {
        if (schema.ValueKind is JsonValueKind.True or JsonValueKind.False)
        {
            return;
        }
        if (schema.ValueKind != JsonValueKind.Object)
        {
            throw new InvalidOperationException(
                $"Telemetry schema '{sourceName}' has a non-schema value at '{pointer}'.");
        }

        foreach (var property in schema.EnumerateObject())
        {
            if (!SupportedSchemaKeywords.Contains(property.Name))
            {
                throw new InvalidOperationException(
                    $"Telemetry schema '{sourceName}' uses unsupported keyword " +
                    $"'{property.Name}' at '{pointer}'.");
            }

            var childPointer = $"{pointer}/{EscapePointerSegment(property.Name)}";
            switch (property.Name)
            {
                case "$defs":
                case "properties":
                    EnsureSchemaMap(property.Value, sourceName, childPointer);
                    break;
                case "allOf":
                case "anyOf":
                case "oneOf":
                    EnsureSchemaArray(property.Value, sourceName, childPointer);
                    break;
                case "not":
                case "items":
                case "if":
                case "then":
                case "else":
                case "additionalProperties":
                case "unevaluatedProperties":
                    EnsureOnlySupportedKeywords(property.Value, sourceName, childPointer);
                    break;
                default:
                    TelemetryCheckpointSchemaLiteralValidator.EnsureKeywordValue(property, sourceName, childPointer);
                    break;
            }
        }
    }

    private static void EnsureSchemaMap(JsonElement value, string sourceName, string pointer)
    {
        if (value.ValueKind != JsonValueKind.Object)
        {
            throw new InvalidOperationException(
                $"Telemetry schema '{sourceName}' requires a schema map at '{pointer}'.");
        }
        foreach (var property in value.EnumerateObject())
        {
            EnsureOnlySupportedKeywords(
                property.Value,
                sourceName,
                $"{pointer}/{EscapePointerSegment(property.Name)}");
        }
    }

    private static void EnsureSchemaArray(JsonElement value, string sourceName, string pointer)
    {
        if (value.ValueKind != JsonValueKind.Array || value.GetArrayLength() == 0)
        {
            throw new InvalidOperationException(
                $"Telemetry schema '{sourceName}' requires a schema array at '{pointer}'.");
        }
        var index = 0;
        foreach (var item in value.EnumerateArray())
        {
            EnsureOnlySupportedKeywords(item, sourceName, $"{pointer}/{index}");
            index++;
        }
    }

    private static string EscapePointerSegment(string value)
        => value.Replace("~", "~0", StringComparison.Ordinal)
            .Replace("/", "~1", StringComparison.Ordinal);
}
