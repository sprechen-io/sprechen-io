namespace Sprechen.Shared;

internal static class LanguageCodeShape
{
    internal static bool TryNormalize(string? raw, out string normalized)
    {
        normalized = string.Empty;

        if (string.IsNullOrWhiteSpace(raw))
        {
            return false;
        }

        var token = raw.Trim();
        var dashIndex = token.IndexOf('-', StringComparison.Ordinal);
        if (dashIndex > 0)
        {
            token = token[..dashIndex];
        }

        token = token.ToLowerInvariant();

        if (token.Length != 2 || !token.All(char.IsLetter))
        {
            return false;
        }

        normalized = token;
        return true;
    }
}
