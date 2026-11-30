using System.Text.Json;

namespace Sprechen.Service.Deepgram.Services;

/// <summary>
/// Leitet sprachabhängige Bestätigungs- und Verneinungsbegriffe aus dem eingebetteten Sprachlexikon ab.
/// </summary>
internal sealed class ConfirmationKeytermVocabulary
{
    private const string CanonicalResourceName =
        "Sprechen.Service.Deepgram.Resources.voice-lexicon-catalog.reference.json";

    private const string ProfilesPropertyName = "yesNoProfiles";
    private const string LanguageCodePropertyName = "languageCode";
    private const string YesTokensPropertyName = "yesTokens";
    private const string NoTokensPropertyName = "noTokens";

    private static readonly ConfirmationKeytermVocabulary DefaultInstance = ReadCanonical();

    private readonly KeytermLanguageMap _keytermsByLanguage;

    internal ConfirmationKeytermVocabulary(IReadOnlyDictionary<string, IEnumerable<string>> keytermsByLanguage)
    {
        _keytermsByLanguage = new KeytermLanguageMap(keytermsByLanguage);
    }

    internal static ConfirmationKeytermVocabulary Default => DefaultInstance;

    /// <summary>
    /// Liefert Bestätigungs- und Verneinungsbegriffe für die Anfragesprache. Ohne passende Sprache bleibt die Liste leer.
    /// </summary>
    internal IReadOnlyList<string> GetKeyterms(string? languageCode)
    {
        return _keytermsByLanguage.GetKeyterms(languageCode);
    }

    private static ConfirmationKeytermVocabulary ReadCanonical()
    {
        try
        {
            var assembly = typeof(ConfirmationKeytermVocabulary).Assembly;
            using var stream = assembly.GetManifestResourceStream(CanonicalResourceName);
            if (stream is null)
            {
                return new ConfirmationKeytermVocabulary(
                    new Dictionary<string, IEnumerable<string>>(StringComparer.Ordinal));
            }

            using var document = JsonDocument.Parse(stream);
            if (!document.RootElement.TryGetProperty(ProfilesPropertyName, out var profiles)
                || profiles.ValueKind != JsonValueKind.Array)
            {
                return new ConfirmationKeytermVocabulary(
                    new Dictionary<string, IEnumerable<string>>(StringComparer.Ordinal));
            }

            var byLanguage = new Dictionary<string, IEnumerable<string>>(StringComparer.Ordinal);
            foreach (var profile in profiles.EnumerateArray())
            {
                if (profile.ValueKind != JsonValueKind.Object
                    || !profile.TryGetProperty(LanguageCodePropertyName, out var lang)
                    || lang.ValueKind != JsonValueKind.String)
                {
                    continue;
                }

                var languageCode = lang.GetString();
                if (string.IsNullOrEmpty(languageCode))
                {
                    continue;
                }

                var tokens = new List<string>();
                AppendTokens(profile, YesTokensPropertyName, tokens);
                AppendTokens(profile, NoTokensPropertyName, tokens);
                byLanguage[languageCode] = tokens;
            }

            return new ConfirmationKeytermVocabulary(byLanguage);
        }
        catch (JsonException)
        {
            return new ConfirmationKeytermVocabulary(
                new Dictionary<string, IEnumerable<string>>(StringComparer.Ordinal));
        }
    }

    private static void AppendTokens(JsonElement profile, string propertyName, List<string> tokens)
    {
        if (!profile.TryGetProperty(propertyName, out var array) || array.ValueKind != JsonValueKind.Array)
        {
            return;
        }

        foreach (var token in array.EnumerateArray())
        {
            if (token.ValueKind == JsonValueKind.String)
            {
                var text = token.GetString();
                if (!string.IsNullOrEmpty(text))
                {
                    tokens.Add(text);
                }
            }
        }
    }
}
