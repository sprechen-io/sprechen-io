using Moq;

namespace Sprechen.Speech.Runtime.Tests.TestDoubles;

internal static class SessionSetupTestData
{
    internal static EarconGuideWorkflow CreateEarconGuideWorkflow(IUserLanguageState userLanguageState)
    {
        var languageResolver = new SettingsVoiceLanguageResolver();
        return new EarconGuideWorkflow(
            userLanguageState,
            Mock.Of<IEarconPlayer>(),
            languageResolver,
            new EarconGuideCatalog(languageResolver));
    }

    internal static string ResolveResourceText(string resourceId, string isoCode)
    {
        Assert.True(VoiceInterfaceModelCatalog.Resources.TryGetResourceText(resourceId, isoCode, out var text));
        return text;
    }
}
