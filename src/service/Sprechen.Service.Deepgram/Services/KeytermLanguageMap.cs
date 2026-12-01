using Sprechen.Service.Abstractions;

namespace Sprechen.Service.Deepgram.Services;

internal sealed class KeytermLanguageMap
{
    private readonly IReadOnlyDictionary<string, IReadOnlyList<string>> _keytermsByLanguage;

    internal KeytermLanguageMap(IReadOnlyDictionary<string, IEnumerable<string>> keytermsByLanguage)
    {
        ArgumentNullException.ThrowIfNull(keytermsByLanguage);

        var projected = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
        foreach (var (language, keyterms) in keytermsByLanguage)
        {
            var iso = LanguageCodeNormalizer.NormalizeIso6391(language);
            if (iso is null || keyterms is null)
            {
                continue;
            }

            var distinct = new List<string>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var keyterm in keyterms)
            {
                if (!string.IsNullOrEmpty(keyterm) && seen.Add(keyterm))
                {
                    distinct.Add(keyterm);
                }
            }

            projected[iso] = distinct;
        }

        _keytermsByLanguage = projected;
    }

    internal IReadOnlyList<string> GetKeyterms(string? languageCode)
    {
        var iso = LanguageCodeNormalizer.NormalizeIso6391(languageCode);
        if (iso is not null && _keytermsByLanguage.TryGetValue(iso, out var keyterms))
        {
            return keyterms;
        }

        return [];
    }
}
