namespace Sprechen.Speech.TestDoubles;

internal sealed class ConfiguredJsResults
{
    private readonly Dictionary<string, object?> _results = new(StringComparer.Ordinal);

    internal static void ValidateIdentifier(string identifier)
    {
        if (string.IsNullOrWhiteSpace(identifier))
        {
            throw new ArgumentException("Identifier is required.", nameof(identifier));
        }
    }

    internal void SetResult(string identifier, object? value)
    {
        ValidateIdentifier(identifier);
        _results[identifier] = value;
    }

    internal void Remove(string identifier) => _results.Remove(identifier);

    internal TValue GetResult<TValue>(string identifier)
    {
        if (!_results.TryGetValue(identifier, out var result))
        {
            throw new InvalidOperationException($"No JS result configured for '{identifier}'.");
        }

        if (result is null)
        {
            return default!;
        }

        if (result is TValue typed)
        {
            return typed;
        }

        throw new InvalidOperationException(
            $"JS result for '{identifier}' has type '{result.GetType().Name}', expected '{typeof(TValue).Name}'.");
    }
}
