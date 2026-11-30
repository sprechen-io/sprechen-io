using Bunit;
using Moq;
using Sprechen.Web.SpeechComponents;

namespace Sprechen.Voice.App.Tests.Components;

[Collection(nameof(VoiceDialogSettingsTabTests))]
public sealed class VoiceDialogSettingsTabDeviceOverrideTests : TestContext
{
    [Fact]
    public void DeviceOverride_WhenChanged_PersistsOverride()
    {
        VoiceDialogSettingsTabFixture.AddCatalogAndDebugConsole(Services, new UserLanguageState());
        var overrideStore = VoiceDialogSettingsTabFixture.AddInMemoryOverrideStore(Services);

        var cut = Render<VoiceDialogSettingsTab>();

        cut.WaitForAssertion(() =>
        {
            Assert.DoesNotContain("Loading.", cut.Markup, StringComparison.Ordinal);
        });

        cut.Find("#voice-dialog-device-override").Change("true");

        cut.WaitForAssertion(() =>
        {
            Assert.True(overrideStore.DeviceAllowBargeInOverride);
        });
    }

    [Fact]
    public void AutoAdvanceDeviceOverride_WhenChanged_PersistsOverride()
    {
        VoiceDialogSettingsTabFixture.AddCatalogAndDebugConsole(Services, new UserLanguageState());
        var overrideStore = VoiceDialogSettingsTabFixture.AddInMemoryOverrideStore(Services);

        var cut = Render<VoiceDialogSettingsTab>();

        cut.WaitForAssertion(() =>
        {
            Assert.DoesNotContain("Loading.", cut.Markup, StringComparison.Ordinal);
        });

        cut.Find("#voice-dialog-auto-advance-device-override").Change("false");

        cut.WaitForAssertion(() =>
        {
            Assert.False(overrideStore.DeviceAutoAdvanceAfterCommitOverride);
            Assert.True(overrideStore.DeviceAutoAdvanceAfterCommitOverride.HasValue);
        });
    }

    [Fact]
    public void DeviceOverride_WhenPersistFails_RevertsSelectionAndShowsWarning()
    {
        VoiceDialogSettingsTabFixture.AddCatalogAndDebugConsole(Services, new UserLanguageState());
        var overrideStore = VoiceDialogSettingsTabFixture.CreateOverrideStoreMock(
            new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase));
        overrideStore.Setup(store => store.SetDeviceAllowBargeInOverrideAsync(true, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("device override failed"));
        Services.AddSingleton(overrideStore.Object);

        var cut = Render<VoiceDialogSettingsTab>();

        cut.WaitForAssertion(() =>
        {
            Assert.DoesNotContain("Loading.", cut.Markup, StringComparison.Ordinal);
        });

        cut.Find("#voice-dialog-device-override").Change("true");

        cut.WaitForAssertion(() =>
        {
            Assert.Equal(string.Empty, cut.Find("#voice-dialog-device-override").GetAttribute("value"));
            Assert.Contains("device override failed", cut.Find(".alert").TextContent, StringComparison.Ordinal);
        });
    }
}
