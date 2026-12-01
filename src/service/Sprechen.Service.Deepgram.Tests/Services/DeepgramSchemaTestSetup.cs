using System.Security.Cryptography;
using System.Text;
using Sprechen.Service.Deepgram.Services;
using Xunit;

namespace Sprechen.Service.Deepgram.Tests.Services;

internal static class DeepgramSchemaTestSetup
{
    public static DeepgramOptions CreateSchemaOptions(
        bool enableCommandKeyterms,
        bool enableWakeWordKeyterms,
        bool enableConfirmationKeyterms)
    {
        return new DeepgramOptions
        {
            ApiKey = "k",
            Endpoint = "https://api.eu.deepgram.com/",
            SttModel = "nova-3-general",
            EnableCommandKeyterms = enableCommandKeyterms,
            EnableWakeWordKeyterms = enableWakeWordKeyterms,
            EnableConfirmationKeyterms = enableConfirmationKeyterms
        };
    }

    public static string[] CreateExampleKeyterms()
        => ["Einfaches Beispiel", "Komplexes Beispiel"];

    public static CommandKeytermVocabulary CreateOverLimitCommandVocabulary()
    {
        return new CommandKeytermVocabulary(
            new Dictionary<string, IEnumerable<string>>(StringComparer.Ordinal)
            {
                ["de"] = Enumerable.Range(0, DeepgramKeytermRequestPolicy.MaximumCount + 1)
                    .Select(index => $"command-{index}")
            });
    }

    public static void AssertDerivedSpellingKeyterms(List<string>? keyterms)
    {
        Assert.NotNull(keyterms);
        Assert.Equal(SpellingKeytermVocabulary.Default.Keyterms, keyterms);
        Assert.Equal(88, keyterms!.Count);
        Assert.Equal(
            "C0455F3A8C91576252BD0131A3DBD864C3816CBB8BE4BD4EE41B1BAE5D920473",
            Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join("\n", keyterms)))));
        Assert.Contains("anton", keyterms!);
    }
}
