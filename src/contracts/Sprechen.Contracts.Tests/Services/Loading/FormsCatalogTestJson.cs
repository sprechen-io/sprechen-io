using System.Text.Json;

namespace Sprechen.Contracts.Tests.Services.Loading;

internal static class FormsCatalogTestJson
{
    public static string?[] ApplicationIds(byte[] composedCatalog)
    {
        using var document = JsonDocument.Parse(composedCatalog);
        return document.RootElement.GetProperty("applications")
            .EnumerateArray()
            .Select(application => application.GetProperty("applicationId").GetString())
            .ToArray();
    }
}
