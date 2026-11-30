namespace Sprechen.Mda.Contracts.Tests.Localization;

internal static class LocalizedTextTestData
{
    internal static Dictionary<string, string> GermanAndEnglishGreetings()
        => new() { ["de"] = "Hallo", ["en"] = "Hello" };
}
