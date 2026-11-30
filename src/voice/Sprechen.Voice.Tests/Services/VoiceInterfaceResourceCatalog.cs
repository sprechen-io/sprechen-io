using System.Text.Json;
using Sprechen.Mda.Contracts.V1.RuntimeArtifacts;

namespace Sprechen.Voice.Tests.Services;

internal static class VoiceInterfaceResourceCatalog
{
    private const string VoiceResourceCatalogPath =
        "dialogmodell/reference-contracts/voice-interface/voice-resource-catalog.reference.json";

    internal static HashSet<string> LoadResourceIds()
    {
        using var document = LoadCatalogDocument();

        return document.RootElement
            .GetProperty("resources")
            .EnumerateArray()
            .Select(resource => resource.GetProperty("id").GetString())
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Select(id => id!)
            .ToHashSet(StringComparer.Ordinal);
    }

    internal static IReadOnlyDictionary<string, string> LoadLocalizedTexts(string resourceId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(resourceId);

        using var document = LoadCatalogDocument();
        foreach (var resource in document.RootElement.GetProperty("resources").EnumerateArray())
        {
            var currentId = resource.GetProperty("id").GetString();
            if (!string.Equals(currentId, resourceId, StringComparison.Ordinal))
            {
                continue;
            }

            var textsElement = resource.GetProperty("texts");
            return textsElement.EnumerateObject()
                .ToDictionary(
                    property => property.Name,
                    property => property.Value.GetString() ?? string.Empty,
                    StringComparer.Ordinal);
        }

        throw new InvalidOperationException($"Resource '{resourceId}' was not found in the embedded voice resource catalog.");
    }

    private static JsonDocument LoadCatalogDocument()
    {
        var json = MdaEmbeddedRuntimeArtifacts.ReadAllBytes(VoiceResourceCatalogPath);
        return JsonDocument.Parse(json);
    }
}
