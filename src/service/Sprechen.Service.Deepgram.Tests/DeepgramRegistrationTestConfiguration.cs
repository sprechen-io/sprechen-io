using Microsoft.Extensions.Configuration;

namespace Sprechen.Service.Deepgram.Tests;

internal static class DeepgramRegistrationTestConfiguration
{
    public const string EuEndpoint = "https://api.eu.deepgram.com/";
    public const string GlobalEndpoint = "https://api.deepgram.com/";

    public static IConfigurationRoot CreateConfiguration(
        string endpoint = EuEndpoint,
        params (string Key, string Value)[] settings)
    {
        var values = new Dictionary<string, string?>
        {
            ["Deepgram:ApiKey"] = "k",
            ["Deepgram:Endpoint"] = endpoint
        };
        foreach (var (key, value) in settings)
        {
            values.Add(key, value);
        }

        return new ConfigurationBuilder().AddInMemoryCollection(values).Build();
    }
}
