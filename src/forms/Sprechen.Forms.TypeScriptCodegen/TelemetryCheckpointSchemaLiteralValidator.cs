using System.Text.Json;
using System.Text.RegularExpressions;

namespace Sprechen.Forms.TypeScriptCodegen;

internal static class TelemetryCheckpointSchemaLiteralValidator
{
    private static readonly HashSet<string> SupportedTypes =
    [
        "null",
        "boolean",
        "string",
        "number",
        "integer",
        "array",
        "object",
    ];

    internal static void EnsureKeywordValue(JsonProperty keyword, string sourceName, string pointer)
    {
        var value = keyword.Value;
        switch (keyword.Name)
        {
            case "$schema":
            case "$id":
            case "$ref":
            case "title":
            case "description":
                EnsureString(value, sourceName, pointer);
                break;
            case "pattern":
                EnsureString(value, sourceName, pointer);
                EnsureValidPattern(value.GetString()!, sourceName, pointer);
                break;
            case "format":
                if (value.ValueKind != JsonValueKind.String || value.GetString() != "date-time")
                {
                    throw new InvalidOperationException(
                        $"Telemetry schema '{sourceName}' uses unsupported format " +
                        $"'{value}' at '{pointer}'.");
                }
                break;
            case "type":
                EnsureSupportedTypes(value, sourceName, pointer);
                break;
            case "enum":
                EnsureNonEmptyUniqueArray(value, sourceName, pointer);
                break;
            case "required":
                EnsureUniqueStringArray(value, sourceName, pointer);
                break;
            case "minLength":
            case "maxLength":
            case "minItems":
            case "maxItems":
                EnsureNonNegativeInteger(value, sourceName, pointer);
                break;
            case "minimum":
            case "maximum":
                EnsureNumber(value, sourceName, pointer);
                break;
            case "const":
                break;
            default:
                throw new InvalidOperationException(
                    $"Telemetry schema '{sourceName}' has no literal validator for keyword " +
                    $"'{keyword.Name}' at '{pointer}'.");
        }
    }

    private static void EnsureSupportedTypes(JsonElement value, string sourceName, string pointer)
    {
        var types = value.ValueKind == JsonValueKind.Array
            ? value.EnumerateArray().ToArray()
            : [value];
        if (types.Length == 0)
        {
            throw new InvalidOperationException(
                $"Telemetry schema '{sourceName}' requires at least one type at '{pointer}'.");
        }
        var uniqueTypes = new HashSet<string>(StringComparer.Ordinal);
        foreach (var type in types)
        {
            if (type.ValueKind != JsonValueKind.String
                || !SupportedTypes.Contains(type.GetString()!)
                || !uniqueTypes.Add(type.GetString()!))
            {
                throw new InvalidOperationException(
                    $"Telemetry schema '{sourceName}' uses unsupported type " +
                    $"'{type}' at '{pointer}'.");
            }
        }
    }

    private static void EnsureString(JsonElement value, string sourceName, string pointer)
    {
        if (value.ValueKind != JsonValueKind.String)
        {
            throw new InvalidOperationException(
                $"Telemetry schema '{sourceName}' requires a string at '{pointer}'.");
        }
    }

    private static void EnsureValidPattern(string value, string sourceName, string pointer)
    {
        try
        {
            _ = new Regex(value, RegexOptions.None, TimeSpan.FromSeconds(1));
        }
        catch (ArgumentException exception)
        {
            throw new InvalidOperationException(
                $"Telemetry schema '{sourceName}' has an invalid pattern at '{pointer}'.", exception);
        }
    }

    private static void EnsureNonEmptyUniqueArray(JsonElement value, string sourceName, string pointer)
    {
        if (value.ValueKind != JsonValueKind.Array || value.GetArrayLength() == 0)
        {
            throw new InvalidOperationException(
                $"Telemetry schema '{sourceName}' requires a non-empty array at '{pointer}'.");
        }
        var entries = new HashSet<string>(StringComparer.Ordinal);
        foreach (var item in value.EnumerateArray())
        {
            if (!entries.Add(item.GetRawText()))
            {
                throw new InvalidOperationException(
                    $"Telemetry schema '{sourceName}' requires unique values at '{pointer}'.");
            }
        }
    }

    private static void EnsureUniqueStringArray(JsonElement value, string sourceName, string pointer)
    {
        if (value.ValueKind != JsonValueKind.Array)
        {
            throw new InvalidOperationException(
                $"Telemetry schema '{sourceName}' requires a string array at '{pointer}'.");
        }
        var entries = new HashSet<string>(StringComparer.Ordinal);
        foreach (var item in value.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.String || !entries.Add(item.GetString()!))
            {
                throw new InvalidOperationException(
                    $"Telemetry schema '{sourceName}' requires unique strings at '{pointer}'.");
            }
        }
    }

    private static void EnsureNonNegativeInteger(JsonElement value, string sourceName, string pointer)
    {
        if (value.ValueKind != JsonValueKind.Number || !value.TryGetInt64(out var number) || number < 0)
        {
            throw new InvalidOperationException(
                $"Telemetry schema '{sourceName}' requires a non-negative integer at '{pointer}'.");
        }
    }

    private static void EnsureNumber(JsonElement value, string sourceName, string pointer)
    {
        if (value.ValueKind != JsonValueKind.Number)
        {
            throw new InvalidOperationException(
                $"Telemetry schema '{sourceName}' requires a number at '{pointer}'.");
        }
    }
}
