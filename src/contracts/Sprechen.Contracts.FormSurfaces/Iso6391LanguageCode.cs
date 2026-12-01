using Sprechen.Shared;

namespace Sprechen.Contracts.FormSurfaces;

/// <summary>
/// Extrahiert einen kleingeschriebenen Sprachcode aus zwei Buchstaben,
/// damit auch Sprachangaben mit Regionszusatz zugeordnet werden können.
/// </summary>
public static class Iso6391LanguageCode
{
    public static bool TryNormalize(string? raw, out string normalized)
        => LanguageCodeShape.TryNormalize(raw, out normalized);
}
