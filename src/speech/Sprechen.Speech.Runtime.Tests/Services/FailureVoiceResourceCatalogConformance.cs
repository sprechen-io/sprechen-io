using System.Text.Json;
using Sprechen.Mda.Contracts.V1.RuntimeArtifacts;

namespace Sprechen.Speech.Runtime.Tests.Services;

internal static class FailureVoiceResourceCatalogConformance
{
    private const string VoiceResourceCatalogPath =
        "dialogmodell/reference-contracts/voice-interface/voice-resource-catalog.reference.json";

    public static void AssertResourceIds(string prefix, IReadOnlyList<string> modeledIds)
    {
        var expectedIds = modeledIds
            .OrderBy(id => id, StringComparer.Ordinal)
            .ToArray();

        using var document = LoadCatalogDocument();
        var actualIds = document
            .RootElement
            .GetProperty("resources")
            .EnumerateArray()
            .Select(resource => resource.GetProperty("id").GetString())
            .Where(id => id?.StartsWith(prefix, StringComparison.Ordinal) == true)
            .Select(id => id!)
            .OrderBy(id => id, StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(expectedIds, actualIds);
    }

    public static void AssertLocalizedTexts(IReadOnlyList<string> modeledIds)
    {
        foreach (var resourceId in modeledIds)
        {
            var localizedTexts = LoadLocalizedTexts(resourceId);

            foreach (var language in VoiceInterfaceModelCatalog.SupportedLanguages)
            {
                Assert.True(
                    localizedTexts.TryGetValue(language, out var text),
                    $"Resource '{resourceId}' is missing language '{language}'.");
                Assert.False(
                    string.IsNullOrWhiteSpace(text),
                    $"Resource '{resourceId}' has empty text for language '{language}'.");
            }
        }
    }

    private static IReadOnlyDictionary<string, string> LoadLocalizedTexts(string resourceId)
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

            return resource.GetProperty("texts")
                .EnumerateObject()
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
