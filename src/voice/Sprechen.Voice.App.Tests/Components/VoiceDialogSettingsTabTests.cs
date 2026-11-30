using Bunit;
using Moq;
using Sprechen.Web.SpeechComponents;
using Sprechen.Voice.App.Tests.TestDoubles;
using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.Voice.App.Tests.Components;

[Collection(nameof(VoiceDialogSettingsTabTests))]
public sealed class VoiceDialogSettingsTabTests : TestContext
{
    [Fact]
    public async Task WhenLoaded_RendersCatalogDefaultsAndStoredOverrides()
    {
        VoiceDialogSettingsTabFixture.AddPopulatedCatalog(Services, new UserLanguageState());
        var browserDebugConsole = new InMemoryBrowserDebugConsole();
        await browserDebugConsole.SetEnabledAsync(true, CancellationToken.None);
        Services.AddSingleton<IBrowserDebugConsole>(browserDebugConsole);
        var overrideStore = new InMemoryVoiceDialogSettingsOverrideStore();
        await overrideStore.SetDeviceAllowBargeInOverrideAsync(false, CancellationToken.None);
        await overrideStore.SetApplicationAllowBargeInOverrideAsync("demo.true", false, CancellationToken.None);
        Services.AddSingleton<IVoiceDialogSettingsOverrideStore>(overrideStore);

        var cut = Render<VoiceDialogSettingsTab>();

        cut.WaitForAssertion(() =>
        {
            Assert.Equal("false", cut.Find("#voice-dialog-device-override").GetAttribute("value"));
            Assert.NotNull(cut.Find("#browser-debug-enabled").GetAttribute("checked"));
            Assert.Contains("Enabled", cut.Find("[data-testid='voice-dialog-catalog-default-demo.true']").TextContent, StringComparison.Ordinal);
            Assert.Contains("Disabled", cut.Find("[data-testid='voice-dialog-catalog-default-demo.false']").TextContent, StringComparison.Ordinal);
            Assert.Equal("false", cut.Find("select[data-application-id='demo.true']").GetAttribute("value"));
        });
    }

    [Fact]
    public void WhenCatalogIsEmpty_RendersNoApplicationsMessage()
    {
        Services.AddSingleton<IUserLanguageState>(new UserLanguageState());
        Services.AddSingleton<IFormsCatalogDataClient>(new FixedFormsCatalogDataClient(new FormsCatalog
        {
            SchemaVersion = "1",
            CatalogVersion = "1"
        }));
        Services.AddSingleton<IBrowserDebugConsole>(new InMemoryBrowserDebugConsole());
        Services.AddSingleton<IVoiceDialogSettingsOverrideStore>(new InMemoryVoiceDialogSettingsOverrideStore());

        var cut = Render<VoiceDialogSettingsTab>();

        cut.WaitForAssertion(() =>
        {
            Assert.Contains("No applications available.", cut.Markup, StringComparison.Ordinal);
        });
    }

    [Fact]
    public void WhenLoadFails_ShowsWarning()
    {
        Services.AddSingleton<IUserLanguageState>(new UserLanguageState());
        var catalogClient = new Mock<IFormsCatalogDataClient>();
        catalogClient.Setup(client => client.GetFormsCatalogAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.FromException<FormsCatalog>(new InvalidOperationException("catalog unavailable")));
        Services.AddSingleton(catalogClient.Object);
        Services.AddSingleton<IBrowserDebugConsole>(new InMemoryBrowserDebugConsole());
        Services.AddSingleton<IVoiceDialogSettingsOverrideStore>(new InMemoryVoiceDialogSettingsOverrideStore());

        var cut = Render<VoiceDialogSettingsTab>();

        cut.WaitForAssertion(() =>
        {
            Assert.Contains("catalog unavailable", cut.Find(".alert").TextContent, StringComparison.Ordinal);
        });
    }

    [Fact]
    public void WhenLoaded_UsesCanonicalApplicationDisplayNamesForCurrentLanguage()
    {
        var userLanguageState = new UserLanguageState();
        userLanguageState.SetSelectedIsoCode("de");
        VoiceDialogSettingsTabFixture.AddPopulatedCatalog(Services, userLanguageState);
        Services.AddSingleton<IBrowserDebugConsole>(new InMemoryBrowserDebugConsole());
        Services.AddSingleton<IVoiceDialogSettingsOverrideStore>(new InMemoryVoiceDialogSettingsOverrideStore());

        var cut = Render<VoiceDialogSettingsTab>();

        cut.WaitForAssertion(() =>
        {
            Assert.Contains("Reiseassistent", cut.Markup, StringComparison.Ordinal);
            Assert.DoesNotContain("Travel assistant", cut.Markup, StringComparison.Ordinal);
        });
    }

    [Fact]
    public void WhenUserLanguageChanges_RerendersLocalizedApplicationDisplayNames()
    {
        var userLanguageState = new UserLanguageState();
        userLanguageState.SetSelectedIsoCode("de");
        VoiceDialogSettingsTabFixture.AddPopulatedCatalog(Services, userLanguageState);
        Services.AddSingleton<IBrowserDebugConsole>(new InMemoryBrowserDebugConsole());
        Services.AddSingleton<IVoiceDialogSettingsOverrideStore>(new InMemoryVoiceDialogSettingsOverrideStore());

        var cut = Render<VoiceDialogSettingsTab>();

        userLanguageState.SetSelectedIsoCode("en");

        cut.WaitForAssertion(() =>
        {
            Assert.Contains("Travel assistant", cut.Markup, StringComparison.Ordinal);
        });
    }
}
