using Moq;

namespace Sprechen.Voice.App.Tests.Components;

internal static class SessionSetupSettingsFixture
{
    internal static IUserLanguageSettingsStore RecordSettingsWrites(Action<UserLanguageSettings> record)
    {
        var settingsStore = new Mock<IUserLanguageSettingsStore>(MockBehavior.Strict);
        settingsStore
            .Setup(store => store.SetAsync(It.IsAny<UserLanguageSettings>(), It.IsAny<CancellationToken>()))
            .Callback<UserLanguageSettings, CancellationToken>((settings, _) => record(settings))
            .Returns(ValueTask.CompletedTask);
        return settingsStore.Object;
    }

    internal static string ResolveResourceText(string resourceId, string isoCode)
    {
        Assert.True(VoiceInterfaceModelCatalog.Resources.TryGetResourceText(resourceId, isoCode, out var text));
        return text;
    }
}
